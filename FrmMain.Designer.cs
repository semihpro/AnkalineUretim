// FrmMain.Designer.cs — Sadeleştirilmiş.
// Karmaşık layout inşası FrmMain.Layout.cs içindeki BuildLayout() metodunda.
// Constructor (FrmMain.cs) InitializeComponent() sonrası BuildLayout() çağırır.
// Bu sayede Visual Studio Form Designer parser sorun yaşamaz.

namespace WindowsFormsApp1
{
    partial class FrmMain
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();
            this.TabsMain = new System.Windows.Forms.TabControl();
            this.TabConnection = new System.Windows.Forms.TabPage();
            this.TabProduction = new System.Windows.Forms.TabPage();
            this.TabEvents = new System.Windows.Forms.TabPage();
            this.GrpConnection = new System.Windows.Forms.GroupBox();
            this.GrpConnect = new System.Windows.Forms.GroupBox();
            this.LblStatus = new System.Windows.Forms.Label();
            this.BtnConnect = new System.Windows.Forms.Button();
            this.TxtIP = new System.Windows.Forms.TextBox();
            this.TxtPort = new System.Windows.Forms.TextBox();
            this.TxtRefresh = new System.Windows.Forms.TextBox();
            this.BtnRead = new System.Windows.Forms.Button();
            this.GrpAnalog = new System.Windows.Forms.GroupBox();
            this.LblAnalog1 = new System.Windows.Forms.Label();
            this.LblAnalog2 = new System.Windows.Forms.Label();
            this.LblAnalog3 = new System.Windows.Forms.Label();
            this.LblAnalog4 = new System.Windows.Forms.Label();
            this.GrpDigitalInputs = new System.Windows.Forms.GroupBox();
            this.LblX0 = new System.Windows.Forms.Label();
            this.LblX1 = new System.Windows.Forms.Label();
            this.LblX2 = new System.Windows.Forms.Label();
            this.LblX3 = new System.Windows.Forms.Label();
            this.LblX4 = new System.Windows.Forms.Label();
            this.LblX5 = new System.Windows.Forms.Label();
            this.LblX6 = new System.Windows.Forms.Label();
            this.LblX7 = new System.Windows.Forms.Label();
            this.PnlX0 = new System.Windows.Forms.Panel();
            this.PnlX1 = new System.Windows.Forms.Panel();
            this.PnlX2 = new System.Windows.Forms.Panel();
            this.PnlX3 = new System.Windows.Forms.Panel();
            this.PnlX4 = new System.Windows.Forms.Panel();
            this.PnlX5 = new System.Windows.Forms.Panel();
            this.PnlX6 = new System.Windows.Forms.Panel();
            this.PnlX7 = new System.Windows.Forms.Panel();
            this.PnlColM1 = new System.Windows.Forms.Panel();
            this.PnlBannerM1 = new System.Windows.Forms.Panel();
            this.LblBannerM1 = new System.Windows.Forms.Label();
            this.LblM1StatusPill = new System.Windows.Forms.Label();
            this.GrpWO1 = new System.Windows.Forms.GroupBox();
            this.CmbWO1 = new System.Windows.Forms.ComboBox();
            this.BtnLoadWO1 = new System.Windows.Forms.Button();
            this.LblUrunAdi1 = new System.Windows.Forms.Label();
            this.LblUrunKodu1 = new System.Windows.Forms.Label();
            this.LblToplam1 = new System.Windows.Forms.Label();
            this.GrpMat1 = new System.Windows.Forms.GroupBox();
            this.GrdMaterials1 = new System.Windows.Forms.DataGridView();
            this.GrpSteps1 = new System.Windows.Forms.GroupBox();
            this.GrdSteps1 = new System.Windows.Forms.DataGridView();
            this.GrpMachine1 = new System.Windows.Forms.GroupBox();
            this.LblM1Step = new System.Windows.Forms.Label();
            this.LblM1Countdown = new System.Windows.Forms.Label();
            this.PrgM1 = new System.Windows.Forms.ProgressBar();
            this.LblM1Status = new System.Windows.Forms.Label();
            this.PnlM1Status = new System.Windows.Forms.Panel();
            this.BtnM1Start = new System.Windows.Forms.Button();
            this.BtnM1Pause = new System.Windows.Forms.Button();
            this.BtnM1Resume = new System.Windows.Forms.Button();
            this.BtnM1Extend = new System.Windows.Forms.Button();
            this.BtnM1Complete = new System.Windows.Forms.Button();
            this.PnlColM2 = new System.Windows.Forms.Panel();
            this.PnlBannerM2 = new System.Windows.Forms.Panel();
            this.LblBannerM2 = new System.Windows.Forms.Label();
            this.LblM2StatusPill = new System.Windows.Forms.Label();
            this.GrpWO2 = new System.Windows.Forms.GroupBox();
            this.CmbWO2 = new System.Windows.Forms.ComboBox();
            this.BtnLoadWO2 = new System.Windows.Forms.Button();
            this.LblUrunAdi2 = new System.Windows.Forms.Label();
            this.LblUrunKodu2 = new System.Windows.Forms.Label();
            this.LblToplam2 = new System.Windows.Forms.Label();
            this.GrpMat2 = new System.Windows.Forms.GroupBox();
            this.GrdMaterials2 = new System.Windows.Forms.DataGridView();
            this.GrpSteps2 = new System.Windows.Forms.GroupBox();
            this.GrdSteps2 = new System.Windows.Forms.DataGridView();
            this.GrpMachine2 = new System.Windows.Forms.GroupBox();
            this.LblM2Step = new System.Windows.Forms.Label();
            this.LblM2Countdown = new System.Windows.Forms.Label();
            this.PrgM2 = new System.Windows.Forms.ProgressBar();
            this.LblM2Status = new System.Windows.Forms.Label();
            this.PnlM2Status = new System.Windows.Forms.Panel();
            this.BtnM2Start = new System.Windows.Forms.Button();
            this.BtnM2Pause = new System.Windows.Forms.Button();
            this.BtnM2Resume = new System.Windows.Forms.Button();
            this.BtnM2Extend = new System.Windows.Forms.Button();
            this.BtnM2Complete = new System.Windows.Forms.Button();
            this.GrpEventLog = new System.Windows.Forms.GroupBox();
            this.LstEvents = new System.Windows.Forms.ListBox();
            this.BtnRefreshEvents = new System.Windows.Forms.Button();
            this.BtnOpenLogFolder = new System.Windows.Forms.Button();
            this.LblLogFile = new System.Windows.Forms.Label();
            this.BtnTour = new System.Windows.Forms.Button();
            this.TmrRead = new System.Windows.Forms.Timer(this.components);
            this.TabsMain.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.GrdMaterials1)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.GrdSteps1)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.GrdMaterials2)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.GrdSteps2)).BeginInit();
            this.SuspendLayout();
            // 
            // TabsMain
            // 
            this.TabsMain.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left)));
            this.TabsMain.Controls.Add(this.TabConnection);
            this.TabsMain.Controls.Add(this.TabProduction);
            this.TabsMain.Controls.Add(this.TabEvents);
            this.TabsMain.Font = new System.Drawing.Font("Segoe UI", 11F, System.Drawing.FontStyle.Bold);
            this.TabsMain.ItemSize = new System.Drawing.Size(160, 30);
            this.TabsMain.Location = new System.Drawing.Point(8, 8);
            this.TabsMain.Name = "TabsMain";
            this.TabsMain.SelectedIndex = 0;
            this.TabsMain.Size = new System.Drawing.Size(1864, 964);
            this.TabsMain.SizeMode = System.Windows.Forms.TabSizeMode.Fixed;
            this.TabsMain.TabIndex = 0;
            // 
            // TabConnection
            // 
            this.TabConnection.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(245)))), ((int)(((byte)(245)))), ((int)(((byte)(248)))));
            this.TabConnection.Location = new System.Drawing.Point(4, 34);
            this.TabConnection.Name = "TabConnection";
            this.TabConnection.Padding = new System.Windows.Forms.Padding(8);
            this.TabConnection.Size = new System.Drawing.Size(1856, 926);
            this.TabConnection.TabIndex = 0;
            this.TabConnection.Text = "  Bağlantı && Sensörler  ";
            // 
            // TabProduction
            // 
            this.TabProduction.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(245)))), ((int)(((byte)(245)))), ((int)(((byte)(248)))));
            this.TabProduction.Location = new System.Drawing.Point(4, 34);
            this.TabProduction.Name = "TabProduction";
            this.TabProduction.Padding = new System.Windows.Forms.Padding(8);
            this.TabProduction.Size = new System.Drawing.Size(1856, 926);
            this.TabProduction.TabIndex = 1;
            this.TabProduction.Text = "  ÜRETİM  ";
            // 
            // TabEvents
            // 
            this.TabEvents.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(245)))), ((int)(((byte)(245)))), ((int)(((byte)(248)))));
            this.TabEvents.Location = new System.Drawing.Point(4, 34);
            this.TabEvents.Name = "TabEvents";
            this.TabEvents.Padding = new System.Windows.Forms.Padding(8);
            this.TabEvents.Size = new System.Drawing.Size(1856, 926);
            this.TabEvents.TabIndex = 2;
            this.TabEvents.Text = "  Olay Kayıtları  ";
            // 
            // GrpConnection
            // 
            this.GrpConnection.Location = new System.Drawing.Point(0, 0);
            this.GrpConnection.Name = "GrpConnection";
            this.GrpConnection.Size = new System.Drawing.Size(200, 100);
            this.GrpConnection.TabIndex = 0;
            this.GrpConnection.TabStop = false;
            // 
            // GrpConnect
            // 
            this.GrpConnect.Location = new System.Drawing.Point(0, 0);
            this.GrpConnect.Name = "GrpConnect";
            this.GrpConnect.Size = new System.Drawing.Size(200, 100);
            this.GrpConnect.TabIndex = 0;
            this.GrpConnect.TabStop = false;
            // 
            // LblStatus
            // 
            this.LblStatus.Location = new System.Drawing.Point(0, 0);
            this.LblStatus.Name = "LblStatus";
            this.LblStatus.Size = new System.Drawing.Size(100, 23);
            this.LblStatus.TabIndex = 0;
            // 
            // BtnConnect
            // 
            this.BtnConnect.Location = new System.Drawing.Point(0, 0);
            this.BtnConnect.Name = "BtnConnect";
            this.BtnConnect.Size = new System.Drawing.Size(75, 23);
            this.BtnConnect.TabIndex = 0;
            // 
            // TxtIP
            // 
            this.TxtIP.Location = new System.Drawing.Point(0, 0);
            this.TxtIP.Name = "TxtIP";
            this.TxtIP.Size = new System.Drawing.Size(100, 20);
            this.TxtIP.TabIndex = 0;
            // 
            // TxtPort
            // 
            this.TxtPort.Location = new System.Drawing.Point(0, 0);
            this.TxtPort.Name = "TxtPort";
            this.TxtPort.Size = new System.Drawing.Size(100, 20);
            this.TxtPort.TabIndex = 0;
            // 
            // TxtRefresh
            // 
            this.TxtRefresh.Location = new System.Drawing.Point(0, 0);
            this.TxtRefresh.Name = "TxtRefresh";
            this.TxtRefresh.Size = new System.Drawing.Size(100, 20);
            this.TxtRefresh.TabIndex = 0;
            // 
            // BtnRead
            // 
            this.BtnRead.Location = new System.Drawing.Point(0, 0);
            this.BtnRead.Name = "BtnRead";
            this.BtnRead.Size = new System.Drawing.Size(75, 23);
            this.BtnRead.TabIndex = 0;
            // 
            // GrpAnalog
            // 
            this.GrpAnalog.Location = new System.Drawing.Point(0, 0);
            this.GrpAnalog.Name = "GrpAnalog";
            this.GrpAnalog.Size = new System.Drawing.Size(200, 100);
            this.GrpAnalog.TabIndex = 0;
            this.GrpAnalog.TabStop = false;
            // 
            // LblAnalog1
            // 
            this.LblAnalog1.Location = new System.Drawing.Point(0, 0);
            this.LblAnalog1.Name = "LblAnalog1";
            this.LblAnalog1.Size = new System.Drawing.Size(100, 23);
            this.LblAnalog1.TabIndex = 0;
            // 
            // LblAnalog2
            // 
            this.LblAnalog2.Location = new System.Drawing.Point(0, 0);
            this.LblAnalog2.Name = "LblAnalog2";
            this.LblAnalog2.Size = new System.Drawing.Size(100, 23);
            this.LblAnalog2.TabIndex = 0;
            // 
            // LblAnalog3
            // 
            this.LblAnalog3.Location = new System.Drawing.Point(0, 0);
            this.LblAnalog3.Name = "LblAnalog3";
            this.LblAnalog3.Size = new System.Drawing.Size(100, 23);
            this.LblAnalog3.TabIndex = 0;
            // 
            // LblAnalog4
            // 
            this.LblAnalog4.Location = new System.Drawing.Point(0, 0);
            this.LblAnalog4.Name = "LblAnalog4";
            this.LblAnalog4.Size = new System.Drawing.Size(100, 23);
            this.LblAnalog4.TabIndex = 0;
            // 
            // GrpDigitalInputs
            // 
            this.GrpDigitalInputs.Location = new System.Drawing.Point(0, 0);
            this.GrpDigitalInputs.Name = "GrpDigitalInputs";
            this.GrpDigitalInputs.Size = new System.Drawing.Size(200, 100);
            this.GrpDigitalInputs.TabIndex = 0;
            this.GrpDigitalInputs.TabStop = false;
            // 
            // LblX0
            // 
            this.LblX0.Location = new System.Drawing.Point(0, 0);
            this.LblX0.Name = "LblX0";
            this.LblX0.Size = new System.Drawing.Size(100, 23);
            this.LblX0.TabIndex = 0;
            // 
            // LblX1
            // 
            this.LblX1.Location = new System.Drawing.Point(0, 0);
            this.LblX1.Name = "LblX1";
            this.LblX1.Size = new System.Drawing.Size(100, 23);
            this.LblX1.TabIndex = 0;
            // 
            // LblX2
            // 
            this.LblX2.Location = new System.Drawing.Point(0, 0);
            this.LblX2.Name = "LblX2";
            this.LblX2.Size = new System.Drawing.Size(100, 23);
            this.LblX2.TabIndex = 0;
            // 
            // LblX3
            // 
            this.LblX3.Location = new System.Drawing.Point(0, 0);
            this.LblX3.Name = "LblX3";
            this.LblX3.Size = new System.Drawing.Size(100, 23);
            this.LblX3.TabIndex = 0;
            // 
            // LblX4
            // 
            this.LblX4.Location = new System.Drawing.Point(0, 0);
            this.LblX4.Name = "LblX4";
            this.LblX4.Size = new System.Drawing.Size(100, 23);
            this.LblX4.TabIndex = 0;
            // 
            // LblX5
            // 
            this.LblX5.Location = new System.Drawing.Point(0, 0);
            this.LblX5.Name = "LblX5";
            this.LblX5.Size = new System.Drawing.Size(100, 23);
            this.LblX5.TabIndex = 0;
            // 
            // LblX6
            // 
            this.LblX6.Location = new System.Drawing.Point(0, 0);
            this.LblX6.Name = "LblX6";
            this.LblX6.Size = new System.Drawing.Size(100, 23);
            this.LblX6.TabIndex = 0;
            // 
            // LblX7
            // 
            this.LblX7.Location = new System.Drawing.Point(0, 0);
            this.LblX7.Name = "LblX7";
            this.LblX7.Size = new System.Drawing.Size(100, 23);
            this.LblX7.TabIndex = 0;
            // 
            // PnlX0
            // 
            this.PnlX0.Location = new System.Drawing.Point(0, 0);
            this.PnlX0.Name = "PnlX0";
            this.PnlX0.Size = new System.Drawing.Size(200, 100);
            this.PnlX0.TabIndex = 0;
            // 
            // PnlX1
            // 
            this.PnlX1.Location = new System.Drawing.Point(0, 0);
            this.PnlX1.Name = "PnlX1";
            this.PnlX1.Size = new System.Drawing.Size(200, 100);
            this.PnlX1.TabIndex = 0;
            // 
            // PnlX2
            // 
            this.PnlX2.Location = new System.Drawing.Point(0, 0);
            this.PnlX2.Name = "PnlX2";
            this.PnlX2.Size = new System.Drawing.Size(200, 100);
            this.PnlX2.TabIndex = 0;
            // 
            // PnlX3
            // 
            this.PnlX3.Location = new System.Drawing.Point(0, 0);
            this.PnlX3.Name = "PnlX3";
            this.PnlX3.Size = new System.Drawing.Size(200, 100);
            this.PnlX3.TabIndex = 0;
            // 
            // PnlX4
            // 
            this.PnlX4.Location = new System.Drawing.Point(0, 0);
            this.PnlX4.Name = "PnlX4";
            this.PnlX4.Size = new System.Drawing.Size(200, 100);
            this.PnlX4.TabIndex = 0;
            // 
            // PnlX5
            // 
            this.PnlX5.Location = new System.Drawing.Point(0, 0);
            this.PnlX5.Name = "PnlX5";
            this.PnlX5.Size = new System.Drawing.Size(200, 100);
            this.PnlX5.TabIndex = 0;
            // 
            // PnlX6
            // 
            this.PnlX6.Location = new System.Drawing.Point(0, 0);
            this.PnlX6.Name = "PnlX6";
            this.PnlX6.Size = new System.Drawing.Size(200, 100);
            this.PnlX6.TabIndex = 0;
            // 
            // PnlX7
            // 
            this.PnlX7.Location = new System.Drawing.Point(0, 0);
            this.PnlX7.Name = "PnlX7";
            this.PnlX7.Size = new System.Drawing.Size(200, 100);
            this.PnlX7.TabIndex = 0;
            // 
            // PnlColM1
            // 
            this.PnlColM1.Location = new System.Drawing.Point(0, 0);
            this.PnlColM1.Name = "PnlColM1";
            this.PnlColM1.Size = new System.Drawing.Size(200, 100);
            this.PnlColM1.TabIndex = 0;
            // 
            // PnlBannerM1
            // 
            this.PnlBannerM1.Location = new System.Drawing.Point(0, 0);
            this.PnlBannerM1.Name = "PnlBannerM1";
            this.PnlBannerM1.Size = new System.Drawing.Size(200, 100);
            this.PnlBannerM1.TabIndex = 0;
            // 
            // LblBannerM1
            // 
            this.LblBannerM1.Location = new System.Drawing.Point(0, 0);
            this.LblBannerM1.Name = "LblBannerM1";
            this.LblBannerM1.Size = new System.Drawing.Size(100, 23);
            this.LblBannerM1.TabIndex = 0;
            // 
            // LblM1StatusPill
            // 
            this.LblM1StatusPill.Location = new System.Drawing.Point(0, 0);
            this.LblM1StatusPill.Name = "LblM1StatusPill";
            this.LblM1StatusPill.Size = new System.Drawing.Size(100, 23);
            this.LblM1StatusPill.TabIndex = 0;
            // 
            // GrpWO1
            // 
            this.GrpWO1.Location = new System.Drawing.Point(0, 0);
            this.GrpWO1.Name = "GrpWO1";
            this.GrpWO1.Size = new System.Drawing.Size(200, 100);
            this.GrpWO1.TabIndex = 0;
            this.GrpWO1.TabStop = false;
            // 
            // CmbWO1
            // 
            this.CmbWO1.Location = new System.Drawing.Point(0, 0);
            this.CmbWO1.Name = "CmbWO1";
            this.CmbWO1.Size = new System.Drawing.Size(121, 21);
            this.CmbWO1.TabIndex = 0;
            // 
            // BtnLoadWO1
            // 
            this.BtnLoadWO1.Location = new System.Drawing.Point(0, 0);
            this.BtnLoadWO1.Name = "BtnLoadWO1";
            this.BtnLoadWO1.Size = new System.Drawing.Size(75, 23);
            this.BtnLoadWO1.TabIndex = 0;
            // 
            // LblUrunAdi1
            // 
            this.LblUrunAdi1.Location = new System.Drawing.Point(0, 0);
            this.LblUrunAdi1.Name = "LblUrunAdi1";
            this.LblUrunAdi1.Size = new System.Drawing.Size(100, 23);
            this.LblUrunAdi1.TabIndex = 0;
            // 
            // LblUrunKodu1
            // 
            this.LblUrunKodu1.Location = new System.Drawing.Point(0, 0);
            this.LblUrunKodu1.Name = "LblUrunKodu1";
            this.LblUrunKodu1.Size = new System.Drawing.Size(100, 23);
            this.LblUrunKodu1.TabIndex = 0;
            // 
            // LblToplam1
            // 
            this.LblToplam1.Location = new System.Drawing.Point(0, 0);
            this.LblToplam1.Name = "LblToplam1";
            this.LblToplam1.Size = new System.Drawing.Size(100, 23);
            this.LblToplam1.TabIndex = 0;
            // 
            // GrpMat1
            // 
            this.GrpMat1.Location = new System.Drawing.Point(0, 0);
            this.GrpMat1.Name = "GrpMat1";
            this.GrpMat1.Size = new System.Drawing.Size(200, 100);
            this.GrpMat1.TabIndex = 0;
            this.GrpMat1.TabStop = false;
            // 
            // GrdMaterials1
            // 
            this.GrdMaterials1.Location = new System.Drawing.Point(0, 0);
            this.GrdMaterials1.Name = "GrdMaterials1";
            this.GrdMaterials1.Size = new System.Drawing.Size(240, 150);
            this.GrdMaterials1.TabIndex = 0;
            // 
            // GrpSteps1
            // 
            this.GrpSteps1.Location = new System.Drawing.Point(0, 0);
            this.GrpSteps1.Name = "GrpSteps1";
            this.GrpSteps1.Size = new System.Drawing.Size(200, 100);
            this.GrpSteps1.TabIndex = 0;
            this.GrpSteps1.TabStop = false;
            // 
            // GrdSteps1
            // 
            this.GrdSteps1.Location = new System.Drawing.Point(0, 0);
            this.GrdSteps1.Name = "GrdSteps1";
            this.GrdSteps1.Size = new System.Drawing.Size(240, 150);
            this.GrdSteps1.TabIndex = 0;
            // 
            // GrpMachine1
            // 
            this.GrpMachine1.Location = new System.Drawing.Point(0, 0);
            this.GrpMachine1.Name = "GrpMachine1";
            this.GrpMachine1.Size = new System.Drawing.Size(200, 100);
            this.GrpMachine1.TabIndex = 0;
            this.GrpMachine1.TabStop = false;
            // 
            // LblM1Step
            // 
            this.LblM1Step.Location = new System.Drawing.Point(0, 0);
            this.LblM1Step.Name = "LblM1Step";
            this.LblM1Step.Size = new System.Drawing.Size(100, 23);
            this.LblM1Step.TabIndex = 0;
            // 
            // LblM1Countdown
            // 
            this.LblM1Countdown.Location = new System.Drawing.Point(0, 0);
            this.LblM1Countdown.Name = "LblM1Countdown";
            this.LblM1Countdown.Size = new System.Drawing.Size(100, 23);
            this.LblM1Countdown.TabIndex = 0;
            // 
            // PrgM1
            // 
            this.PrgM1.Location = new System.Drawing.Point(0, 0);
            this.PrgM1.Name = "PrgM1";
            this.PrgM1.Size = new System.Drawing.Size(100, 23);
            this.PrgM1.TabIndex = 0;
            // 
            // LblM1Status
            // 
            this.LblM1Status.Location = new System.Drawing.Point(0, 0);
            this.LblM1Status.Name = "LblM1Status";
            this.LblM1Status.Size = new System.Drawing.Size(100, 23);
            this.LblM1Status.TabIndex = 0;
            // 
            // PnlM1Status
            // 
            this.PnlM1Status.Location = new System.Drawing.Point(0, 0);
            this.PnlM1Status.Name = "PnlM1Status";
            this.PnlM1Status.Size = new System.Drawing.Size(200, 100);
            this.PnlM1Status.TabIndex = 0;
            // 
            // BtnM1Start
            // 
            this.BtnM1Start.Location = new System.Drawing.Point(0, 0);
            this.BtnM1Start.Name = "BtnM1Start";
            this.BtnM1Start.Size = new System.Drawing.Size(75, 23);
            this.BtnM1Start.TabIndex = 0;
            // 
            // BtnM1Pause
            // 
            this.BtnM1Pause.Location = new System.Drawing.Point(0, 0);
            this.BtnM1Pause.Name = "BtnM1Pause";
            this.BtnM1Pause.Size = new System.Drawing.Size(75, 23);
            this.BtnM1Pause.TabIndex = 0;
            // 
            // BtnM1Resume
            // 
            this.BtnM1Resume.Location = new System.Drawing.Point(0, 0);
            this.BtnM1Resume.Name = "BtnM1Resume";
            this.BtnM1Resume.Size = new System.Drawing.Size(75, 23);
            this.BtnM1Resume.TabIndex = 0;
            // 
            // BtnM1Extend
            // 
            this.BtnM1Extend.Location = new System.Drawing.Point(0, 0);
            this.BtnM1Extend.Name = "BtnM1Extend";
            this.BtnM1Extend.Size = new System.Drawing.Size(75, 23);
            this.BtnM1Extend.TabIndex = 0;
            // 
            // BtnM1Complete
            // 
            this.BtnM1Complete.Location = new System.Drawing.Point(0, 0);
            this.BtnM1Complete.Name = "BtnM1Complete";
            this.BtnM1Complete.Size = new System.Drawing.Size(75, 23);
            this.BtnM1Complete.TabIndex = 0;
            // 
            // PnlColM2
            // 
            this.PnlColM2.Location = new System.Drawing.Point(0, 0);
            this.PnlColM2.Name = "PnlColM2";
            this.PnlColM2.Size = new System.Drawing.Size(200, 100);
            this.PnlColM2.TabIndex = 0;
            // 
            // PnlBannerM2
            // 
            this.PnlBannerM2.Location = new System.Drawing.Point(0, 0);
            this.PnlBannerM2.Name = "PnlBannerM2";
            this.PnlBannerM2.Size = new System.Drawing.Size(200, 100);
            this.PnlBannerM2.TabIndex = 0;
            // 
            // LblBannerM2
            // 
            this.LblBannerM2.Location = new System.Drawing.Point(0, 0);
            this.LblBannerM2.Name = "LblBannerM2";
            this.LblBannerM2.Size = new System.Drawing.Size(100, 23);
            this.LblBannerM2.TabIndex = 0;
            // 
            // LblM2StatusPill
            // 
            this.LblM2StatusPill.Location = new System.Drawing.Point(0, 0);
            this.LblM2StatusPill.Name = "LblM2StatusPill";
            this.LblM2StatusPill.Size = new System.Drawing.Size(100, 23);
            this.LblM2StatusPill.TabIndex = 0;
            // 
            // GrpWO2
            // 
            this.GrpWO2.Location = new System.Drawing.Point(0, 0);
            this.GrpWO2.Name = "GrpWO2";
            this.GrpWO2.Size = new System.Drawing.Size(200, 100);
            this.GrpWO2.TabIndex = 0;
            this.GrpWO2.TabStop = false;
            // 
            // CmbWO2
            // 
            this.CmbWO2.Location = new System.Drawing.Point(0, 0);
            this.CmbWO2.Name = "CmbWO2";
            this.CmbWO2.Size = new System.Drawing.Size(121, 21);
            this.CmbWO2.TabIndex = 0;
            // 
            // BtnLoadWO2
            // 
            this.BtnLoadWO2.Location = new System.Drawing.Point(0, 0);
            this.BtnLoadWO2.Name = "BtnLoadWO2";
            this.BtnLoadWO2.Size = new System.Drawing.Size(75, 23);
            this.BtnLoadWO2.TabIndex = 0;
            // 
            // LblUrunAdi2
            // 
            this.LblUrunAdi2.Location = new System.Drawing.Point(0, 0);
            this.LblUrunAdi2.Name = "LblUrunAdi2";
            this.LblUrunAdi2.Size = new System.Drawing.Size(100, 23);
            this.LblUrunAdi2.TabIndex = 0;
            // 
            // LblUrunKodu2
            // 
            this.LblUrunKodu2.Location = new System.Drawing.Point(0, 0);
            this.LblUrunKodu2.Name = "LblUrunKodu2";
            this.LblUrunKodu2.Size = new System.Drawing.Size(100, 23);
            this.LblUrunKodu2.TabIndex = 0;
            // 
            // LblToplam2
            // 
            this.LblToplam2.Location = new System.Drawing.Point(0, 0);
            this.LblToplam2.Name = "LblToplam2";
            this.LblToplam2.Size = new System.Drawing.Size(100, 23);
            this.LblToplam2.TabIndex = 0;
            // 
            // GrpMat2
            // 
            this.GrpMat2.Location = new System.Drawing.Point(0, 0);
            this.GrpMat2.Name = "GrpMat2";
            this.GrpMat2.Size = new System.Drawing.Size(200, 100);
            this.GrpMat2.TabIndex = 0;
            this.GrpMat2.TabStop = false;
            // 
            // GrdMaterials2
            // 
            this.GrdMaterials2.Location = new System.Drawing.Point(0, 0);
            this.GrdMaterials2.Name = "GrdMaterials2";
            this.GrdMaterials2.Size = new System.Drawing.Size(240, 150);
            this.GrdMaterials2.TabIndex = 0;
            // 
            // GrpSteps2
            // 
            this.GrpSteps2.Location = new System.Drawing.Point(0, 0);
            this.GrpSteps2.Name = "GrpSteps2";
            this.GrpSteps2.Size = new System.Drawing.Size(200, 100);
            this.GrpSteps2.TabIndex = 0;
            this.GrpSteps2.TabStop = false;
            // 
            // GrdSteps2
            // 
            this.GrdSteps2.Location = new System.Drawing.Point(0, 0);
            this.GrdSteps2.Name = "GrdSteps2";
            this.GrdSteps2.Size = new System.Drawing.Size(240, 150);
            this.GrdSteps2.TabIndex = 0;
            // 
            // GrpMachine2
            // 
            this.GrpMachine2.Location = new System.Drawing.Point(0, 0);
            this.GrpMachine2.Name = "GrpMachine2";
            this.GrpMachine2.Size = new System.Drawing.Size(200, 100);
            this.GrpMachine2.TabIndex = 0;
            this.GrpMachine2.TabStop = false;
            // 
            // LblM2Step
            // 
            this.LblM2Step.Location = new System.Drawing.Point(0, 0);
            this.LblM2Step.Name = "LblM2Step";
            this.LblM2Step.Size = new System.Drawing.Size(100, 23);
            this.LblM2Step.TabIndex = 0;
            // 
            // LblM2Countdown
            // 
            this.LblM2Countdown.Location = new System.Drawing.Point(0, 0);
            this.LblM2Countdown.Name = "LblM2Countdown";
            this.LblM2Countdown.Size = new System.Drawing.Size(100, 23);
            this.LblM2Countdown.TabIndex = 0;
            // 
            // PrgM2
            // 
            this.PrgM2.Location = new System.Drawing.Point(0, 0);
            this.PrgM2.Name = "PrgM2";
            this.PrgM2.Size = new System.Drawing.Size(100, 23);
            this.PrgM2.TabIndex = 0;
            // 
            // LblM2Status
            // 
            this.LblM2Status.Location = new System.Drawing.Point(0, 0);
            this.LblM2Status.Name = "LblM2Status";
            this.LblM2Status.Size = new System.Drawing.Size(100, 23);
            this.LblM2Status.TabIndex = 0;
            // 
            // PnlM2Status
            // 
            this.PnlM2Status.Location = new System.Drawing.Point(0, 0);
            this.PnlM2Status.Name = "PnlM2Status";
            this.PnlM2Status.Size = new System.Drawing.Size(200, 100);
            this.PnlM2Status.TabIndex = 0;
            // 
            // BtnM2Start
            // 
            this.BtnM2Start.Location = new System.Drawing.Point(0, 0);
            this.BtnM2Start.Name = "BtnM2Start";
            this.BtnM2Start.Size = new System.Drawing.Size(75, 23);
            this.BtnM2Start.TabIndex = 0;
            // 
            // BtnM2Pause
            // 
            this.BtnM2Pause.Location = new System.Drawing.Point(0, 0);
            this.BtnM2Pause.Name = "BtnM2Pause";
            this.BtnM2Pause.Size = new System.Drawing.Size(75, 23);
            this.BtnM2Pause.TabIndex = 0;
            // 
            // BtnM2Resume
            // 
            this.BtnM2Resume.Location = new System.Drawing.Point(0, 0);
            this.BtnM2Resume.Name = "BtnM2Resume";
            this.BtnM2Resume.Size = new System.Drawing.Size(75, 23);
            this.BtnM2Resume.TabIndex = 0;
            // 
            // BtnM2Extend
            // 
            this.BtnM2Extend.Location = new System.Drawing.Point(0, 0);
            this.BtnM2Extend.Name = "BtnM2Extend";
            this.BtnM2Extend.Size = new System.Drawing.Size(75, 23);
            this.BtnM2Extend.TabIndex = 0;
            // 
            // BtnM2Complete
            // 
            this.BtnM2Complete.Location = new System.Drawing.Point(0, 0);
            this.BtnM2Complete.Name = "BtnM2Complete";
            this.BtnM2Complete.Size = new System.Drawing.Size(75, 23);
            this.BtnM2Complete.TabIndex = 0;
            // 
            // GrpEventLog
            // 
            this.GrpEventLog.Location = new System.Drawing.Point(0, 0);
            this.GrpEventLog.Name = "GrpEventLog";
            this.GrpEventLog.Size = new System.Drawing.Size(200, 100);
            this.GrpEventLog.TabIndex = 0;
            this.GrpEventLog.TabStop = false;
            // 
            // LstEvents
            // 
            this.LstEvents.Location = new System.Drawing.Point(0, 0);
            this.LstEvents.Name = "LstEvents";
            this.LstEvents.Size = new System.Drawing.Size(120, 96);
            this.LstEvents.TabIndex = 0;
            // 
            // BtnRefreshEvents
            // 
            this.BtnRefreshEvents.Location = new System.Drawing.Point(0, 0);
            this.BtnRefreshEvents.Name = "BtnRefreshEvents";
            this.BtnRefreshEvents.Size = new System.Drawing.Size(75, 23);
            this.BtnRefreshEvents.TabIndex = 0;
            // 
            // BtnOpenLogFolder
            // 
            this.BtnOpenLogFolder.Location = new System.Drawing.Point(0, 0);
            this.BtnOpenLogFolder.Name = "BtnOpenLogFolder";
            this.BtnOpenLogFolder.Size = new System.Drawing.Size(75, 23);
            this.BtnOpenLogFolder.TabIndex = 0;
            // 
            // LblLogFile
            // 
            this.LblLogFile.Location = new System.Drawing.Point(0, 0);
            this.LblLogFile.Name = "LblLogFile";
            this.LblLogFile.Size = new System.Drawing.Size(100, 23);
            this.LblLogFile.TabIndex = 0;
            // 
            // BtnTour
            // 
            this.BtnTour.Location = new System.Drawing.Point(0, 0);
            this.BtnTour.Name = "BtnTour";
            this.BtnTour.Size = new System.Drawing.Size(75, 23);
            this.BtnTour.TabIndex = 0;
            // 
            // TmrRead
            // 
            this.TmrRead.Interval = 500;
            this.TmrRead.Tick += new System.EventHandler(this.TmrRead_Tick);
            // 
            // FrmMain
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 17F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.AutoScroll = true;
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(245)))), ((int)(((byte)(245)))), ((int)(((byte)(248)))));
            this.ClientSize = new System.Drawing.Size(1880, 980);
            this.Controls.Add(this.TabsMain);
            this.Font = new System.Drawing.Font("Segoe UI", 10F);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.None;
            this.KeyPreview = true;
            this.MinimumSize = new System.Drawing.Size(1280, 720);
            this.Name = "FrmMain";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "ModbusTCP - PLC Kontrol & Üretim Yönetimi (DVP-12SE)";
            this.WindowState = System.Windows.Forms.FormWindowState.Maximized;
            this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.FrmMain_FormClosing);
            this.Load += new System.EventHandler(this.FrmMain_Load);
            this.KeyDown += new System.Windows.Forms.KeyEventHandler(this.FrmMain_KeyDown);
            this.TabsMain.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.GrdMaterials1)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.GrdSteps1)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.GrdMaterials2)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.GrdSteps2)).EndInit();
            this.ResumeLayout(false);

        }

        #endregion

        // ============== Tab Control ==============
        private System.Windows.Forms.TabControl TabsMain;
        private System.Windows.Forms.TabPage TabConnection;
        private System.Windows.Forms.TabPage TabProduction;
        private System.Windows.Forms.TabPage TabEvents;

        // ============== Bağlantı ==============
        private System.Windows.Forms.GroupBox GrpConnection;
        private System.Windows.Forms.GroupBox GrpConnect;
        private System.Windows.Forms.Button BtnConnect;
        private System.Windows.Forms.Label LblStatus;
        private System.Windows.Forms.TextBox TxtIP;
        private System.Windows.Forms.TextBox TxtPort;
        private System.Windows.Forms.TextBox TxtRefresh;
        private System.Windows.Forms.Button BtnRead;

        // ============== Analog ==============
        private System.Windows.Forms.GroupBox GrpAnalog;
        private System.Windows.Forms.Label LblAnalog1;
        private System.Windows.Forms.Label LblAnalog2;
        private System.Windows.Forms.Label LblAnalog3;
        private System.Windows.Forms.Label LblAnalog4;

        // ============== Dijital Girişler ==============
        private System.Windows.Forms.GroupBox GrpDigitalInputs;
        private System.Windows.Forms.Label LblX0;
        private System.Windows.Forms.Label LblX1;
        private System.Windows.Forms.Label LblX2;
        private System.Windows.Forms.Label LblX3;
        private System.Windows.Forms.Label LblX4;
        private System.Windows.Forms.Label LblX5;
        private System.Windows.Forms.Label LblX6;
        private System.Windows.Forms.Label LblX7;
        private System.Windows.Forms.Panel PnlX0;
        private System.Windows.Forms.Panel PnlX1;
        private System.Windows.Forms.Panel PnlX2;
        private System.Windows.Forms.Panel PnlX3;
        private System.Windows.Forms.Panel PnlX4;
        private System.Windows.Forms.Panel PnlX5;
        private System.Windows.Forms.Panel PnlX6;
        private System.Windows.Forms.Panel PnlX7;

        // ============== M1 Kolon ==============
        private System.Windows.Forms.Panel    PnlColM1;
        private System.Windows.Forms.Panel    PnlBannerM1;
        private System.Windows.Forms.Label    LblBannerM1;
        private System.Windows.Forms.Label    LblM1StatusPill;
        private System.Windows.Forms.GroupBox GrpWO1;
        private System.Windows.Forms.ComboBox CmbWO1;
        private System.Windows.Forms.Button   BtnLoadWO1;
        private System.Windows.Forms.Label    LblUrunAdi1;
        private System.Windows.Forms.Label    LblUrunKodu1;
        private System.Windows.Forms.Label    LblToplam1;
        private System.Windows.Forms.GroupBox GrpMat1;
        private System.Windows.Forms.DataGridView GrdMaterials1;
        private System.Windows.Forms.GroupBox GrpSteps1;
        private System.Windows.Forms.DataGridView GrdSteps1;
        private System.Windows.Forms.GroupBox GrpMachine1;
        private System.Windows.Forms.Label    LblM1Step;
        private System.Windows.Forms.Label    LblM1Countdown;
        private System.Windows.Forms.ProgressBar PrgM1;
        private System.Windows.Forms.Label    LblM1Status;
        private System.Windows.Forms.Panel    PnlM1Status;
        private System.Windows.Forms.Button   BtnM1Start;
        private System.Windows.Forms.Button   BtnM1Pause;
        private System.Windows.Forms.Button   BtnM1Resume;
        private System.Windows.Forms.Button   BtnM1Extend;
        private System.Windows.Forms.Button   BtnM1Complete;

        // ============== M2 Kolon ==============
        private System.Windows.Forms.Panel    PnlColM2;
        private System.Windows.Forms.Panel    PnlBannerM2;
        private System.Windows.Forms.Label    LblBannerM2;
        private System.Windows.Forms.Label    LblM2StatusPill;
        private System.Windows.Forms.GroupBox GrpWO2;
        private System.Windows.Forms.ComboBox CmbWO2;
        private System.Windows.Forms.Button   BtnLoadWO2;
        private System.Windows.Forms.Label    LblUrunAdi2;
        private System.Windows.Forms.Label    LblUrunKodu2;
        private System.Windows.Forms.Label    LblToplam2;
        private System.Windows.Forms.GroupBox GrpMat2;
        private System.Windows.Forms.DataGridView GrdMaterials2;
        private System.Windows.Forms.GroupBox GrpSteps2;
        private System.Windows.Forms.DataGridView GrdSteps2;
        private System.Windows.Forms.GroupBox GrpMachine2;
        private System.Windows.Forms.Label    LblM2Step;
        private System.Windows.Forms.Label    LblM2Countdown;
        private System.Windows.Forms.ProgressBar PrgM2;
        private System.Windows.Forms.Label    LblM2Status;
        private System.Windows.Forms.Panel    PnlM2Status;
        private System.Windows.Forms.Button   BtnM2Start;
        private System.Windows.Forms.Button   BtnM2Pause;
        private System.Windows.Forms.Button   BtnM2Resume;
        private System.Windows.Forms.Button   BtnM2Extend;
        private System.Windows.Forms.Button   BtnM2Complete;

        // ============== Olay Log ==============
        private System.Windows.Forms.GroupBox GrpEventLog;
        private System.Windows.Forms.ListBox  LstEvents;
        private System.Windows.Forms.Button   BtnRefreshEvents;
        private System.Windows.Forms.Button   BtnOpenLogFolder;
        private System.Windows.Forms.Label    LblLogFile;

        // ============== Tur ==============
        private System.Windows.Forms.Button BtnTour;

        // ============== Ayarlar ==============
        private System.Windows.Forms.Button BtnSettings;

        // ============== Timer ==============
        private System.Windows.Forms.Timer TmrRead;
    }
}
