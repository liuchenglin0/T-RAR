use std::ffi::{c_void, OsString};
use std::fs::{self, File};
use std::io::{BufWriter, Read, Write};
use std::os::windows::ffi::OsStringExt;
use std::path::{Path, PathBuf};
use std::sync::atomic::{AtomicBool, AtomicI32, Ordering};
use std::sync::Mutex;
use rars::{ArchiveVersion, Builder, EntrySource, Timestamp, WriteProgress, WriteProgressEvent, WriterResources};

const MAGIC: &[u8; 8] = b"TRAR5N01";
static LAST_ERROR: Mutex<String> = Mutex::new(String::new());

fn set_error(msg: String) {
    if let Ok(mut e) = LAST_ERROR.lock() { *e = msg; }
}

fn from_wide(ptr: *const u16) -> Option<String> {
    if ptr.is_null() { return None; }
    let mut len = 0usize;
    unsafe {
        while *ptr.add(len) != 0 { len += 1; }
        let slice = std::slice::from_raw_parts(ptr, len);
        Some(OsString::from_wide(slice).to_string_lossy().into_owned())
    }
}

#[no_mangle]
pub extern "system" fn TRarGetLastError(buf: *mut u16, cap: u32) -> u32 {
    let msg = LAST_ERROR.lock().map(|e| e.clone()).unwrap_or_default();
    let wide: Vec<u16> = msg.encode_utf16().chain(std::iter::once(0)).collect();
    if buf.is_null() || cap == 0 { return wide.len() as u32; }
    let n = std::cmp::min(wide.len(), cap as usize);
    unsafe { std::ptr::copy_nonoverlapping(wide.as_ptr(), buf, n); }
    n as u32
}

struct Entry {
    dir: bool,
    sec: i64,
    nanos: u32,
    name: String,
    path: String,
}

struct Manifest {
    archive: String,
    password: String,
    comment: String,
    level: u32,
    flags: u32,
    volume: u64,
    recovery: u32,
    entries: Vec<Entry>,
}

fn read_u32(r: &mut dyn Read) -> Result<u32, String> {
    let mut b = [0u8; 4];
    r.read_exact(&mut b).map_err(|e| format!("读取清单失败: {e}"))?;
    Ok(u32::from_le_bytes(b))
}
fn read_u64(r: &mut dyn Read) -> Result<u64, String> {
    let mut b = [0u8; 8];
    r.read_exact(&mut b).map_err(|e| format!("读取清单失败: {e}"))?;
    Ok(u64::from_le_bytes(b))
}
fn read_i64(r: &mut dyn Read) -> Result<i64, String> {
    let mut b = [0u8; 8];
    r.read_exact(&mut b).map_err(|e| format!("读取清单失败: {e}"))?;
    Ok(i64::from_le_bytes(b))
}
fn read_u8(r: &mut dyn Read) -> Result<u8, String> {
    let mut b = [0u8; 1];
    r.read_exact(&mut b).map_err(|e| format!("读取清单失败: {e}"))?;
    Ok(b[0])
}
fn read_str(r: &mut dyn Read) -> Result<String, String> {
    let n = read_u32(r)? as usize;
    if n > 16 * 1024 * 1024 { return Err("清单字段过长".into()); }
    let mut b = vec![0u8; n];
    r.read_exact(&mut b).map_err(|e| format!("读取清单失败: {e}"))?;
    String::from_utf8(b).map_err(|e| format!("清单不是 UTF-8: {e}"))
}

fn parse_manifest(path: &Path) -> Result<Manifest, String> {
    let mut f = File::open(path).map_err(|e| format!("打开清单失败: {e}"))?;
    let mut magic = [0u8; 8];
    f.read_exact(&mut magic).map_err(|e| format!("读取清单失败: {e}"))?;
    if &magic != MAGIC { return Err("清单格式不正确".into()); }
    let level = read_u32(&mut f)?;
    let flags = read_u32(&mut f)?;
    let volume = read_u64(&mut f)?;
    let recovery = read_u32(&mut f)?;
    let count = read_u32(&mut f)? as usize;
    if count > 10_000_000 { return Err("项目数量过多".into()); }
    let archive = read_str(&mut f)?;
    let password = read_str(&mut f)?;
    let comment = read_str(&mut f)?;
    let mut entries = Vec::with_capacity(count);
    for _ in 0..count {
        let dir = read_u8(&mut f)? != 0;
        let sec = read_i64(&mut f)?;
        let nanos = read_u32(&mut f)?;
        let name = read_str(&mut f)?;
        let path = read_str(&mut f)?;
        entries.push(Entry { dir, sec, nanos, name, path });
    }
    Ok(Manifest { archive, password, comment, level, flags, volume, recovery, entries })
}

pub type ProgressCallback = extern "system" fn(i32, *const u16, *mut c_void) -> i32;

struct Progress {
    cb: ProgressCallback,
    user: *mut c_void,
    cancelled: AtomicBool,
    last_pct: AtomicI32,
}
unsafe impl Send for Progress {}
unsafe impl Sync for Progress {}

impl WriteProgress for Progress {
    fn report(&self, event: WriteProgressEvent<'_>) {
        let mut pct = -1i32;
        let mut status = String::new();
        match event {
            WriteProgressEvent::Advanced { completed_bytes, total_bytes, .. } => {
                if total_bytes > 0 {
                    pct = ((completed_bytes.saturating_mul(100)) / total_bytes).min(100) as i32;
                }
            }
            WriteProgressEvent::EntryStarted { name, .. } => {
                status = String::from_utf8_lossy(name).into_owned();
            }
            WriteProgressEvent::OperationFinished { .. } => { pct = 100; }
            _ => {}
        }
        if pct < 0 && status.is_empty() { return; }
        let last = self.last_pct.load(Ordering::Relaxed);
        if pct >= 0 && pct == last && status.is_empty() { return; }
        if pct >= 0 { self.last_pct.store(pct, Ordering::Relaxed); }
        let wide: Vec<u16> = status.encode_utf16().chain(std::iter::once(0)).collect();
        let rc = (self.cb)(if pct < 0 { last } else { pct }, wide.as_ptr(), self.user);
        if rc != 0 { self.cancelled.store(true, Ordering::Relaxed); }
    }

    fn is_cancelled(&self) -> bool {
        self.cancelled.load(Ordering::Relaxed)
    }
}

fn build_archive(m: &Manifest, progress: &Progress) -> Result<(), String> {
    let level = m.level.min(5);
    let mut b = Builder::new(ArchiveVersion::Rar50);
    b = if level == 0 { b.store(true) } else { b.compression_level(Some(level as u8)) };
    b = b.solid((m.flags & 1) != 0)
        .header_encryption((m.flags & 2) != 0)
        .password(if m.password.is_empty() { None } else { Some(m.password.clone().into_bytes()) })
        .comment(if m.comment.is_empty() { None } else { Some(m.comment.clone().into_bytes()) });
    if m.recovery > 0 { b = b.recovery_percent(Some(m.recovery as u64)); }
    if m.volume > 0 { b = b.volume_size(Some(m.volume as usize)); }

    for e in &m.entries {
        let timestamp = Timestamp::new(e.sec, e.nanos);
        let name = e.name.as_bytes().to_vec();
        if e.dir {
            b.add_directory(name, timestamp, None).map_err(|x| format!("添加目录 {}: {x}", e.name))?;
        } else {
            b.add_source(name, EntrySource::from_path(&e.path), timestamp, None)
                .map_err(|x| format!("添加文件 {}: {x}", e.name))?;
        }
    }

    let archive = PathBuf::from(&m.archive);
    if let Some(parent) = archive.parent() {
        if !parent.as_os_str().is_empty() {
            fs::create_dir_all(parent).map_err(|e| format!("创建目录失败: {e}"))?;
        }
    }
    if m.volume > 0 {
        let _ = b.write_volumes_to_path(&archive, true, &WriterResources::default(), Some(progress))
            .map_err(|e| format!("写入分卷失败: {e}"))?;
    } else {
        let file = File::create(&archive).map_err(|e| format!("创建压缩包失败: {e}"))?;
        let mut out = BufWriter::new(file);
        b.write_to(&mut out, &WriterResources::default(), Some(progress))
            .map_err(|e| format!("写入压缩包失败: {e}"))?;
        out.flush().map_err(|e| format!("写入压缩包失败: {e}"))?;
    }
    Ok(())
}

#[no_mangle]
pub extern "system" fn CreateArchive(manifest_utf16: *const u16, cb: ProgressCallback, user: *mut c_void) -> i32 {
    let manifest_path = match from_wide(manifest_utf16) {
        Some(s) => PathBuf::from(s),
        None => { set_error("清单路径为空".into()); return 1; }
    };
    let manifest = match parse_manifest(&manifest_path) {
        Ok(m) => m,
        Err(e) => { set_error(e); return 1; }
    };
    let progress = Progress { cb, user, cancelled: AtomicBool::new(false), last_pct: AtomicI32::new(-1) };
    match build_archive(&manifest, &progress) {
        Ok(()) => 0,
        Err(e) => {
            set_error(e);
            if progress.cancelled.load(Ordering::Relaxed) { 3 } else { 2 }
        }
    }
}
