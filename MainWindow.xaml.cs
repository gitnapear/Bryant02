using SNL;
using System.Reflection;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using FontFamily = System.Windows.Media.FontFamily;
using TextBox = System.Windows.Controls.TextBox;

namespace Bryant02
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
#if DEBUG
        public bool bDebug = true;
#else
		public bool bDebug = false;
#endif
        public SNL.CSN_Asm Info = null;
        public SNL.CSN_Security security = null;
        public int RenderTier = 0;
        public string sDir;
        public float Thick;
        public float ID;
        public float Yield;
        public bool bDG = false;
        public string sFormula1 = "p = Y/2 + Y/2 * [1 - (1 - 2t/ID)^2]";
        public string sFormula2 = "p = Y * 2t/ID";

        //++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++
        public MainWindow()
        {
            InitializeComponent();
        }
        //=======================================================================
        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            Info = new CSN_Asm(Assembly.GetExecutingAssembly());
            security = new CSN_Security();
            sDir = security.sExeDirectory;
            //           MessageBox.Show("After Info and security");
            bool b = security.isAdministrator; string st;
            RenderTier = (RenderCapability.Tier >> 16);

            this.FontWeight = FontWeights.Bold;
            this.FontStyle = FontStyles.Italic;

            st = Info.sTitle + " ver " + Info.sVersion + ", for " + security.sUser +
                ", Render Tier " + RenderTier.ToString("D")
                + ", " + (Info.Is64 ? "64" : "32") + "-bit "
                + (bDebug ? " -Debug-" : "-Release-");
            Title = st;

            SetupPrinterCB();

            Yield = Properties.Settings.Default.Yield;
            ID = Properties.Settings.Default.ID;
            Thick = Properties.Settings.Default.Thick;

            float wd = (float)SBR.RenderSize.Width;
            int ix, nc = SBR.Items.Count;
            for (ix = 0; ix < nc; ix++)
            {
                TextBox t = (TextBox)SBR.Items[ix];
                if (t is null) continue;
                t.Width = wd / nc;
                t.TextAlignment = TextAlignment.Left;
                t.FontFamily = new FontFamily("Times New Roman");
                t.FontWeight = FontWeights.Bold;
                t.FontSize = 20;
            }
            Display();

        }
        //=======================================================================
        private void Display()
        {
            YieldTB.Text = Yield.ToString("F0");
            IDTB.Text = ID.ToString("F3");
            ThickTB.Text = Thick.ToString("F3");

        }
        //=======================================================================
        private void OnNew(object sender, RoutedEventArgs e)
        {

        }
        //=======================================================================
        private void OnOpen(object sender, RoutedEventArgs e)
        {

        }
        //=======================================================================
        private void OnSaveAs(object sender, RoutedEventArgs e)
        {

        }
        //=======================================================================
        private void OnQuit(object sender, RoutedEventArgs e)
        {
            Close();

        }
        //....................................................................
        private static float Calc1(float thick, float ID, float Y, out float depth)
        {
            float d1 = 2 * thick / ID;
            float d2 = 1 - d1;
            float d3 = d2 * d2;
            float d4 = (1 - d3) / 2;
            float ans = Y * d4;
            depth = ans * 33.0f / 14.7f;
            return ans;
        }
        //....................................................................
        private static float Calc2(float thick, float ID, float Y, out float depth)
        {
            float d1 = Y * 2 * thick / ID;
            depth = d1 * 33.0f / 14.7f;
            return d1;
        }


    }
}