using SNL;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Printing;
using System.Linq;
using System.Printing;
using System.Security.Cryptography.Pkcs;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Forms;
using System.Windows.Interop;
using Brush = System.Drawing.Brush;
using Brushes = System.Drawing.Brushes;
using Button = System.Windows.Controls.Button;
using Color = System.Drawing.Color;
using Font = System.Drawing.Font;
using FontStyle = System.Drawing.FontStyle;
using Pen = System.Drawing.Pen;
using Point = System.Drawing.Point;
using PrintDialog = System.Windows.Forms.PrintDialog;
using SB = System.Drawing.SolidBrush;

namespace Bryant02
{
    public partial class MainWindow : Window
    {
        private uint pageno = 0;
        private int ixItem = 0;
        private PrinterSettings PS = null;
        private PrintDocument PD = null;
        public bool bPreview = false;
        private StringFormat sfl;
        private StringFormat sfc;
        private StringFormat sfr;
        private FontStyle fsi, fsb, fsib;
        private const string sPP = "Palatino Linotype";
        private const char SQ = (char)0xB2;
        private const char sum = 'Σ';
        private const string sFF = "Courier New";
        private const string sVF = "Times New Roman";
        private bool byArea = true;
        private bool byDiff = false;
        private bool byft = false;


        private System.Windows.Media.Color SWMBlack = System.Windows.Media.Colors.Black;
        public IEnumerable<PrintQueue> QList;

        public bool onepage = true;
        //================================================================
        public void InitializePrint()
        {
            fsi = System.Drawing.FontStyle.Italic;
            fsb = System.Drawing.FontStyle.Bold;
            fsib = fsi | fsb;
            sfl = new StringFormat(StringFormatFlags.FitBlackBox);
            sfl.LineAlignment = StringAlignment.Center;
            sfc = new StringFormat(sfl);
            sfc.Alignment = StringAlignment.Center;
            sfr = new StringFormat(sfc);

            sfr.Alignment = StringAlignment.Far;
            sfl.LineAlignment = StringAlignment.Near;
            sfl.Alignment = StringAlignment.Near;
            sfr.LineAlignment = StringAlignment.Near;
            sfr.Alignment = StringAlignment.Far;
            sfc.Alignment = StringAlignment.Center;
            sfc.LineAlignment = StringAlignment.Near;
        }
        //================================================================
        private void SetupPrinterCB()
        {
            string sdp, st; int ix, np, i = -1;
            PrintDialog dlg = new PrintDialog();
            PS = dlg.PrinterSettings;
            PD = new PrintDocument();
            sdp = dlg.PrinterSettings.PrinterName;

            PrintersCB.BeginInit();
            PrintersCB.Items.Clear();
            np = PrinterSettings.InstalledPrinters.Count;

            for (i = 0, ix = 0; ix < np; ix++)
            {
                st = PrinterSettings.InstalledPrinters[ix];
                PrintersCB.Items.Add(st);
                if (sdp == st) i = ix;
            }
            if (i >= 0) PrintersCB.SelectedIndex = i;
            PrintersCB.EndInit();

            InitializePrint();
            dlg.Dispose();
        }
        //=======================================================================
        private void SetupPrintQueueList(System.Windows.Controls.ComboBox ServersCB)
        {
            string sQ = string.Empty, se = string.Empty;
            try
            {
                if (PS is null) PS = new PrinterSettings();
                System.Windows.Controls.PrintDialog PrtDlg = new System.Windows.Controls.PrintDialog();
                PrintQueue DQ = PrtDlg.PrintQueue;

                string sdefault = DQ.Name;
                int i = 0, ix = 0;

                QList = GetAllPrinterQueues();
                ServersCB.BeginInit();
                ServersCB.Items.Clear();
                foreach (PrintQueue Q in QList)
                {
                    sQ = Q.Name;
                    ServersCB.Items.Add(Q.Name);
                    if (Q.Name == sdefault) ix = i;
                    i += 1;
                }
                ServersCB.SelectedIndex = ix;
                ServersCB.EndInit();
            }
            catch (Exception exp)
            {
                se = "Error while building list of PrintQueues at "
                + "\nQueue: " + sQ
                + "\nError code: " + exp.Message
                + "\nStack: " + exp.StackTrace;
                System.Windows.Forms.MessageBox.Show(se);
            }
        }
        //......................................................................
        public static IEnumerable<PrintQueue> GetAllPrinterQueues()
        {
            using (var printServer = new LocalPrintServer())
            {
                foreach (string printerName in System.Drawing.Printing.PrinterSettings.InstalledPrinters.OfType<string>())
                {
                    var match = System.Text.RegularExpressions.Regex.Match(printerName, @"(?<machine>\\\\.*?)\\(?<queue>.*)");
                    yield return match.Success ?
                        new PrintServer(match.Groups["machine"].Value).GetPrintQueue(match.Groups["queue"].Value) :
                        printServer.GetPrintQueue(printerName);
                }
            }
        }
        //===================================================================
        private void OnPrinterSetup(object sender, RoutedEventArgs e)
        {
            string sPrinter = PrintersCB.SelectedItem.ToString();
            if (PS is null) return;
            if (!PS.IsValid)
            {
                System.Windows.MessageBox.Show(PS.PrinterName + " not a valid printer.");
                return;
            }
            WindowInteropHelper helper = new WindowInteropHelper(this);
            if (helper is null) return;
            CSN_Printing.OpenPrinterPropertiesDialog(PS, helper.Handle);
        }
        //================================================================
        private PrintPreviewDialog SetupToPrint(bool bLandscape, string DocName)
        {
            PrintPreviewDialog dlg = new PrintPreviewDialog();
            PrintDocument doc = new PrintDocument();
            doc.DocumentName = DocName;
            PS.DefaultPageSettings.Landscape = bLandscape;
            doc.PrinterSettings = PS;
            dlg.Document = doc;

            System.Windows.Forms.Form form = dlg.FindForm();
            form.WindowState = FormWindowState.Maximized;
            form.Text = "To print on " + PS.PrinterName + " click on printer icon on far left.";
            form.FormBorderStyle = FormBorderStyle.FixedDialog;
            form.MaximizeBox = false;

            dlg.ShowIcon = false;
            dlg.UseAntiAlias = true;
            ixItem = 0;
            pageno = 0;
            return dlg;

        }
        //================================================================
        private void OnChangePrinter(object sender, SelectionChangedEventArgs e)
        {
            string sname = PrintersCB.SelectedItem.ToString();
            PS.PrinterName = sname;
        }
        //        public delegate int Comparison<in T>(T left, T right);
        private static PrintPageEventHandler PPEH;
        //       private delegate void System.Drawing.Printing.PrintPageEventHandler.
        //      private delegate SDP.PrintPageEventHandler.PrtPage(object obj, PrintPageEventArgs e);   //generic print function
        //       private PrtPage PP;
        //===========================================================
        private void OnPrint(object sender, RoutedEventArgs e)
        {
            string se = string.Empty;
            PrintPreviewDialog dlg = new PrintPreviewDialog();
            PrintDocument doc = new PrintDocument();
            doc.DocumentName = CSNUtil.yymmdd(DateTime.Now) + "_" + Info.sTitle + "_" + "Bryant";
            PS.DefaultPageSettings.Landscape = true;
            doc.PrinterSettings = PS;
            dlg.Document = doc;

            Form form = dlg.FindForm();
            SetupForm(form);

            dlg.ShowIcon = false;
            dlg.UseAntiAlias = true;
            ixItem = 0;
            pageno = 1;
            doc.PrintPage += PrintChartPage;
            System.Windows.Forms.DialogResult dr = dlg.ShowDialog();
            ixItem = 0;
            pageno = 1;
            doc.Dispose();
            dlg.Dispose();

        }
        //===============================================================
        private void PrintChartPage(object sender, PrintPageEventArgs e)
        {

            PrintDocument Doc = sender as PrintDocument;
            bPreview = Doc.PrintController.IsPreview;

            float fr = 2.1f, to = 2.5f, delta = 0.01f;

            ResetAlignments();
            Graphics g = e.Graphics; string st, stitle;
            Brush brb = new SB(Color.Black);
            Brush brg = new SB(Color.Green);
            Brush brm = new SB(Color.Magenta);

            Pen pnb = new Pen(Color.Black); pnb.Width = 1;
            Pen png = new Pen(Color.Green); png.Width = 1;
            Pen pnm = new Pen(Color.Magenta); png.Width = 1;

            RectangleF R = e.MarginBounds;
            SizeF hm = new SizeF(e.PageSettings.HardMarginX, e.PageSettings.HardMarginY);
            if (!bPreview) { R.X -= hm.Width; R.Y -= hm.Height; }
            Rectangle rA = new Rectangle((int)R.X, (int)R.Y, (int)R.Width, (int)R.Height);

            Rectangle rC = rA; rC.Height -= 100;
            g.DrawRectangle(pnb, rC);
            DrawFs(g, rC, fr, to, png, pnm);

            Font f1 = new Font(sVF, 20, fsib, GraphicsUnit.Pixel);
            g.DrawString(sFormula1, f1, brg, rC.Left + 20, rA.Bottom - f1.Height, sfl);
            stitle = " Bryant Stress Chart with fixed Yield and Inside Diameter";
            g.DrawString(sFormula2, f1, brm, rC.Right - 20, rA.Bottom - f1.Height, sfr);
            st = sFormula1 + "  vs  " + sFormula2;
            PrtHdrFtr(g, rA, hm, stitle, st, 0);
            e.HasMorePages = false;
        }
        //===============================================================
        private void DrawFs(Graphics g, Rectangle rC, float fr, float to, Pen p1, Pen p2)
        {
            Font font = new Font(sVF, 15, fsib, GraphicsUnit.Pixel);

            int ix = 0, inc = 45;
            float depth, dy, delta = to - fr, dpos = delta / rC.Width;
            float pos = fr, x, p, y;
            float Y = 83000.0f, wd = 0.5f;
            float pl1 = Calc1(fr, ID, Y, out depth), pu1 = Calc1(to, ID, Y, out depth), ht1 = pu1 - pl1;
            float pl2 = Calc2(fr, ID, Y, out depth), pu2 = Calc2(to, ID, Y, out depth), ht2 = pu2 - pl2;
            x = rC.Left;
            while (x < rC.Right)
            {
                p = (float)Calc1(pos, ID, Y, out depth);
                dy = p - pl1;
                y = rC.Bottom - ((p - pl1) / ht1) * rC.Height;
                g.DrawEllipse(p1, x, y, wd, wd);

                p = (float)Calc2(pos, ID, Y, out depth);
                dy = p - pl2;
                y = rC.Bottom - ((p - pl2) / ht2) * rC.Height;
                g.DrawEllipse(p2, x, y, wd, wd);
                pos += dpos;
                x += 1;
                if (ix % inc == 0) DrawInfo(g, rC, font, pos, p, x, y, fr, to, p1, p2);
                ix += 1;
            }
        }
        //===============================================================
        private void DrawInfo(Graphics g, Rectangle rC, Font ff, float pp, float pre, float x, float y, float fr, float to, Pen p1, Pen p2)
        {
            if (pp == fr || pp == to) return;
            g.DrawLine(p1, x, rC.Top, x, rC.Bottom+10);
            g.DrawLine(p1, rC.Left, y, rC.Right, y);
            string st = pp.ToString("f3")+" in";
            Point pt = new Point((int)x + ff.Height/2 , rC.Bottom + 35);
            g.TranslateTransform(pt.X, pt.Y);
            g.RotateTransform(90);
            g.DrawString(st, ff, Brushes.Black, 0, 0, sfc);
            g.ResetTransform();
            g.DrawLine(p1, rC.Left, y, rC.Right, y);
            st = pre.ToString("f0") + " psi";
            g.DrawString(st, ff, Brushes.Black, rC.Left, y - ff.Height / 2, sfr);
            st = (pre * 33 / 14.7f).ToString("f0") + " feet";
            g.DrawString(st, ff, Brushes.Black, rC.Right, y - ff.Height / 2, sfl);
        }

        //===============================================================
        private void SetupForm(System.Windows.Forms.Form form)
        {
            float em = form.Width / 20f;
            form.WindowState = FormWindowState.Maximized;
            form.Font = new Font("Times New Roman", em, System.Drawing.FontStyle.Bold, GraphicsUnit.Pixel);
            form.Text = "To print on " + PS.PrinterName + " click on printer icon on far left.";
            form.FormBorderStyle = FormBorderStyle.FixedDialog;
            form.MaximizeBox = false;
        }
        //================================================================
        private void ResetAlignments()
        {
            sfl.Alignment = StringAlignment.Near;
            sfr.Alignment = StringAlignment.Far;
            sfc.Alignment = StringAlignment.Center;
            sfl.LineAlignment = StringAlignment.Near;
            sfc.LineAlignment = StringAlignment.Near;
            sfr.LineAlignment = StringAlignment.Near;
        }
        //======================================================================
        private void PrtHdrFtr(Graphics g, System.Drawing.Rectangle rA, SizeF hm,
            string sTitle, string subtitle, uint pgno)
        {//header
            string st, sn; PointF cp; SizeF cwd; float dh;
            const float ppi = 96;
            if (hm.Height < 11) hm.Height = 11;     //for PDF files
            //compute height of font for title
            System.Drawing.FontStyle fs = System.Drawing.FontStyle.Bold;
            System.Drawing.FontStyle fsi = fs | System.Drawing.FontStyle.Italic;
            dh = rA.Y - hm.Height;                  //available print height (assume 1" at top)
            if (dh <= 0) return;                        //safety check

            bool bWTS = false;
            float raw = rA.Width / 200.0f;
            cwd = new SizeF(dh * 1.78f / 3.0f, dh / 3.0f);
            float ht = bWTS ? cwd.Height * 2 : cwd.Height;
            Font font = new Font("Times New Roman", ht, fs, GraphicsUnit.Pixel);
            SizeF szz = g.MeasureString(sTitle, font); //assume 96 pixels/inch
            float x, y, wdf = szz.Width / ppi;
            if (wdf > raw)
            {
                do
                {
                    float oldsize = font.Size;
                    font = new Font("Times New Roman", font.Size * 0.9f, fs, GraphicsUnit.Pixel);
                    float newsize = font.Size;
                } while ((g.MeasureString(sTitle, font).Width / ppi) > raw);
            }

            cp = new PointF((float)(rA.Left + rA.Width / 2), hm.Height);            //midpoint
            Font fonti = new Font(font.FontFamily, font.Height * 0.75f, fsi, GraphicsUnit.Pixel);

            SolidBrush brb = new SolidBrush(Color.Black);
            Pen blkpen = new Pen(Color.Black); blkpen.Width = 1;    //create pen
            StringFormat sf = new StringFormat();
            sf.Alignment = StringAlignment.Center;

            Bitmap img = Properties.Resources.Lofargram;
            y = hm.Height;
            float dx = rA.Width * 0.75f, dy = (rA.Top - y) / 3;
            RectangleF rimg = new RectangleF(hm.Width, (int)y, 80, 80);
            ////draw header
            g.DrawImage(img, rimg);
            //           g.FillRectangle(Brushes.Navy, rimg);
            y += rimg.Height;
            y = hm.Height;
            dy = 1.025f * font.Height;
            ht = bWTS ? font.Height * 1.75f : font.Height;
            Font wfont = new Font(sVF, ht, System.Drawing.FontStyle.Bold, GraphicsUnit.Pixel);

            g.DrawString(sTitle, wfont, brb, cp.X, y, sf); y += wfont.Height;
            if (subtitle != null) g.DrawString(subtitle, wfont, brb, cp.X, y, sf); cp.Y += font.Height;
            fonti.Dispose();
            font.Dispose();

            //create new font for footer
            Font bfont = new Font(font.FontFamily, cwd.Height * .6f, fs, GraphicsUnit.Pixel);
            Font smlfont = new Font(font.FontFamily, bfont.Height / 2, fs, GraphicsUnit.Pixel);

            if (!bWTS)
            {
                //draw footer
                sn = DateTime.Now.ToLongDateString(); st = sn;
                if (pgno > 0) { sn = pgno.ToString(); st += ", page "; st += sn; }
                cp.Y = rA.Bottom;
                g.DrawString(st, smlfont, brb, cp, sf);
                sfl.LineAlignment = StringAlignment.Near;
                sfr.LineAlignment = StringAlignment.Near;

                char cpy = (char)169;
                st = "Copyright " + cpy + Info.sCopyright;
                string syear = DateTime.Now.Year.ToString("0000");
                if (!st.Contains(syear)) st = st + " - " + syear;
                g.DrawString(st, smlfont, brb, rA.Left, rA.Bottom, sfl);
                st = Info.sTitle + ", version:" + Info.sVersion;
                g.DrawString(st, smlfont, brb, rA.Right, rA.Bottom, sfr);
            }

            //draw border
            blkpen.Width = 1;
            g.DrawRectangle(blkpen, rA);

            smlfont.Dispose();
            bfont.Dispose();
            sf.Dispose();
            brb.Dispose();
            blkpen.Dispose();
            font.Dispose();
        }
        //................................................................
        private static float DrawHeader(Graphics g, RectangleF rA, Font font, Pen p1, Brush black, float[] colwd, string[] sHeader)
        {
            float x, y; int ix; StringFormat sf = new StringFormat();
            sf.Alignment = StringAlignment.Center;
            //draw vertical lines
            x = rA.Left;
            y = rA.Top;
            for (ix = 0; ix < colwd.Length; ix++)
            {
                g.DrawLine(p1, x + colwd[ix], rA.Top, x + colwd[ix], rA.Bottom); x += colwd[ix];
            }
            //draw header
            for (x = rA.Left, ix = 0; ix < colwd.Length; ix++)
            {
                g.DrawString(sHeader[ix], font, Brushes.Black, x + colwd[ix] / 2, y, sf); x += colwd[ix];
            }
            y += font.Height;
            g.DrawLine(p1, rA.Left, y, rA.Right, y);
            return y;

        }
        //......................................................................
        private static float[] GetColVector(float width, float[] pcv)
        {
            float sum = 0; int i;
            float[] v = new float[pcv.Length];
            for (i = 0; i < pcv.Length - 1; i++)
            {
                v[i] = pcv[i] * width;
                sum += v[i];
            }
            v[i] = width - sum; //last element is remaining width
            return v;
        }
    }
}
