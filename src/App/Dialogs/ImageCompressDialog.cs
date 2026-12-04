using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;

namespace JackyLau.Compressor
{
    public class ImageCompressDialog : BaseDialog
    {
        private List<string> files = new List<string>();
        private InputBox outputBox;
        private ComboBox qualityBox;
        private ComboBox resizeBox;
        private CheckBox smallerBox;
        private Label countLabel;
        private bool working;

        public ImageCompressDialog()
            : base("图片压缩", 640, 500)
        {
            Body.Padding = new Padding(26, 14, 26, 18);

            Label title = new Label();
            title.Text = "批量压缩 JPG / PNG / BMP 图片";
            title.Font = Theme.Font(12f, FontStyle.Bold);
            title.ForeColor = Theme.Text;
            title.SetBounds(26, 12, 560, 28);
            Body.Controls.Add(title);

            Label tip = new Label();
            tip.Text = "支持调整质量与最长边尺寸；默认只保留比原图更小的结果。";
            tip.Font = Theme.Font(8.6f, FontStyle.Regular);
            tip.ForeColor = Theme.SubText;
            tip.SetBounds(26, 42, 580, 20);
            Body.Controls.Add(tip);

            AppButton select = new AppButton();
            select.Text = "添加图片...";
            select.SetBounds(26, 78, 120, 34);
            select.Click += delegate { SelectFiles(); };
            Body.Controls.Add(select);

            countLabel = new Label();
            countLabel.Text = "尚未选择图片";
            countLabel.Font = Theme.Font(8.8f, FontStyle.Regular);
            countLabel.ForeColor = Theme.Muted;
            countLabel.SetBounds(158, 84, 430, 22);
            Body.Controls.Add(countLabel);

            Label lo = MakeLabel("输出文件夹");
            lo.SetBounds(26, 130, 120, 20);
            Body.Controls.Add(lo);
            outputBox = new InputBox();
            outputBox.Placeholder = "默认在原图目录下建立“压缩图片”文件夹";
            outputBox.SetBounds(26, 152, 470, 34);
            Body.Controls.Add(outputBox);
            AppButton browse = new AppButton();
            browse.Text = "浏览...";
            browse.SetBounds(506, 152, 82, 34);
            browse.Click += delegate { BrowseOutput(); };
            Body.Controls.Add(browse);

            Label lq = MakeLabel("JPEG 质量");
            lq.SetBounds(26, 204, 120, 20);
            Body.Controls.Add(lq);
            qualityBox = MakeCombo(26, 226, 140);
            qualityBox.Items.AddRange(new object[] { "高（90）", "中（80）", "低（70）" });
            qualityBox.SelectedIndex = 1;
            Body.Controls.Add(qualityBox);

            Label lr = MakeLabel("最长边");
            lr.SetBounds(190, 204, 120, 20);
            Body.Controls.Add(lr);
            resizeBox = MakeCombo(190, 226, 160);
            resizeBox.Items.AddRange(new object[] { "保持原始尺寸", "1920 px", "1280 px", "800 px" });
            resizeBox.SelectedIndex = 0;
            Body.Controls.Add(resizeBox);

            smallerBox = new CheckBox();
            smallerBox.Text = "仅保留更小的文件";
            smallerBox.Font = Theme.Font(8.8f, FontStyle.Regular);
            smallerBox.ForeColor = Theme.Text;
            smallerBox.Checked = true;
            smallerBox.SetBounds(374, 228, 180, 22);
            Body.Controls.Add(smallerBox);

            Label note = new Label();
            note.Text = "PNG / BMP 会重新编码；JPEG 会按所选质量重新压缩。原图不会被修改。";
            note.Font = Theme.Font(8.2f, FontStyle.Regular);
            note.ForeColor = Theme.Muted;
            note.SetBounds(26, 276, 580, 38);
            Body.Controls.Add(note);

            int by = 500 - 46 - 18 - 38;
            AppButton cancel = new AppButton();
            cancel.Text = "取消";
            cancel.SetBounds(526, by, 88, 38);
            cancel.Click += delegate { Close(); };
            Body.Controls.Add(cancel);

            AppButton start = new AppButton();
            start.Text = "开始压缩";
            start.Primary = true;
            start.SetBounds(414, by, 102, 38);
            start.Click += delegate { StartCompress(); };
            Body.Controls.Add(start);
        }

        private Label MakeLabel(string text)
        {
            Label l = new Label();
            l.Text = text;
            l.Font = Theme.Font(8.8f, FontStyle.Regular);
            l.ForeColor = Theme.Text;
            l.BackColor = Color.White;
            return l;
        }

        private ComboBox MakeCombo(int x, int y, int w)
        {
            ComboBox c = new ComboBox();
            c.DropDownStyle = ComboBoxStyle.DropDownList;
            c.FlatStyle = FlatStyle.Standard;
            c.Font = Theme.Font(9f, FontStyle.Regular);
            c.SetBounds(x, y, w, 28);
            return c;
        }

        private void SelectFiles()
        {
            OpenFileDialog dlg = new OpenFileDialog();
            dlg.Title = "选择要压缩的图片";
            dlg.Multiselect = true;
            dlg.Filter = "图片文件 (*.jpg;*.jpeg;*.png;*.bmp)|*.jpg;*.jpeg;*.png;*.bmp|所有文件 (*.*)|*.*";
            if (dlg.ShowDialog(this) != DialogResult.OK) return;
            files.Clear();
            foreach (string f in dlg.FileNames)
            {
                string ext = Path.GetExtension(f).ToLowerInvariant();
                if (ext == ".jpg" || ext == ".jpeg" || ext == ".png" || ext == ".bmp") files.Add(f);
            }
            if (files.Count == 0)
            {
                countLabel.Text = "没有可处理的 JPG / PNG / BMP 图片";
                return;
            }
            countLabel.Text = "已选择 " + files.Count + " 张图片";
            if (string.IsNullOrEmpty(outputBox.Text))
            {
                outputBox.Text = Path.Combine(Path.GetDirectoryName(files[0]), "压缩图片");
            }
        }

        private void BrowseOutput()
        {
            FolderBrowserDialog dlg = new FolderBrowserDialog();
            dlg.Description = "选择压缩后图片的保存文件夹";
            dlg.ShowNewFolderButton = true;
            if (dlg.ShowDialog(this) == DialogResult.OK) outputBox.Text = dlg.SelectedPath;
        }

        private int Quality
        {
            get { return qualityBox.SelectedIndex == 0 ? 90 : (qualityBox.SelectedIndex == 1 ? 80 : 70); }
        }

        private int MaxEdge
        {
            get
            {
                switch (resizeBox.SelectedIndex)
                {
                    case 1: return 1920;
                    case 2: return 1280;
                    case 3: return 800;
                    default: return 0;
                }
            }
        }

        private void StartCompress()
        {
            if (working) return;
            if (files.Count == 0)
            {
                AppMessageBox.Show(this, "请先添加图片", "请选择至少一张 JPG / PNG / BMP 图片。", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            string outDir = outputBox.Text.Trim();
            if (string.IsNullOrEmpty(outDir))
            {
                AppMessageBox.Show(this, "请选择输出文件夹", "请指定压缩后图片的保存位置。", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            try { if (!Directory.Exists(outDir)) Directory.CreateDirectory(outDir); }
            catch (Exception ex)
            {
                AppMessageBox.Show(this, "无法创建文件夹", ex.Message, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            working = true;
            ProgressDialog pd = new ProgressDialog("图片压缩", "正在准备...");
            long saved = 0;
            int done = 0;
            int skipped = 0;
            int failed = 0;
            pd.Work = delegate(Action<int> progress, Action<string> status, Func<bool> cancel)
            {
                for (int i = 0; i < files.Count; i++)
                {
                    if (cancel != null && cancel()) return new OperationResult { Success = false, Cancelled = true, Message = "操作已取消" };
                    string input = files[i];
                    string name = Path.GetFileName(input);
                    if (status != null) status("正在处理：" + name + "（" + (i + 1) + "/" + files.Count + "）");
                    try
                    {
                        long before = new FileInfo(input).Length;
                        string output = Path.Combine(outDir, Path.GetFileNameWithoutExtension(input) + "_compressed" + Path.GetExtension(input).ToLowerInvariant());
                        long after = ImageCompressor.Compress(input, output, Quality, MaxEdge, smallerBox.Checked);
                        if (after < 0) skipped++;
                        else { done++; saved += Math.Max(0, before - after); }
                    }
                    catch { failed++; }
                    if (progress != null) progress((i + 1) * 100 / files.Count);
                }
                string msg = "已压缩 " + done + " 张";
                if (skipped > 0) msg += "，跳过 " + skipped + " 张（未变小）";
                if (failed > 0) msg += "，失败 " + failed + " 张";
                if (saved > 0) msg += "，节省 " + Theme.FormatSize(saved);
                return new OperationResult { Success = failed == 0, Message = msg, ProducedPath = outDir };
            };
            pd.ShowDialog(this);
            working = false;
            if (pd.Error != null)
            {
                AppMessageBox.Show(this, "压缩失败", pd.Error.Message, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            if (pd.Result == null) return;
            if (pd.Result.Cancelled) return;
            AppMessageBox.Show(this, pd.Result.Success ? "图片压缩完成" : "部分图片压缩失败", pd.Result.Message + "\n\n输出位置：\n" + outDir, MessageBoxButtons.OK, pd.Result.Success ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
        }

        private static void TryDelete(string path)
        {
            try { if (File.Exists(path)) File.Delete(path); } catch { }
        }
    }
}
