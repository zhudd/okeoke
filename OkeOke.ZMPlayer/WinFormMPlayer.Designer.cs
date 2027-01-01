namespace OkeOke.ZMPlayer
{
    partial class WinFormMPlayer
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
           try
           {
              if (disposing && (components != null))
              {
                 components.Dispose();
              }
              base.Dispose(disposing);
           }
           catch { }
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
           this.components = new System.ComponentModel.Container();
           System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(WinFormMPlayer));
           this.pnlPlayer = new System.Windows.Forms.Panel();
           this.pbxCdgViewer = new System.Windows.Forms.PictureBox();
           this.elementHost1 = new System.Windows.Forms.Integration.ElementHost();
           this.lrcViewer1 = new OkeOke.ZMPlayer.LRCViewer();
           this.TimerVista = new System.Windows.Forms.Timer(this.components);
           this.pnlControl = new System.Windows.Forms.Panel();
           this.btnPlay = new OkeOke.ZMPlayer.SkinButton();
           this.btnPause = new OkeOke.ZMPlayer.SkinButton();
           this.trackPosition = new OkeOke.ZMPlayer.VISTA_Track();
           this.BTN_Open = new OkeOke.ZMPlayer.SkinButton();
           this.BTN_Stop = new OkeOke.ZMPlayer.SkinButton();
           this.btnMuteOff = new OkeOke.ZMPlayer.SkinButton();
           this.tbrVolume = new OkeOke.ZMPlayer.VISTA_Track();
           this.BTN_FullScreen = new OkeOke.ZMPlayer.SkinButton();
           this.lblDurationTime = new System.Windows.Forms.Label();
           this.lblCurrentTime = new System.Windows.Forms.Label();
           this.pnlLeft = new System.Windows.Forms.PictureBox();
           this.pnlRight = new System.Windows.Forms.PictureBox();
           this.pnlFill = new System.Windows.Forms.PictureBox();
           this.BTN_Mute_On = new OkeOke.ZMPlayer.SkinButton();
           this.pnlCenter = new System.Windows.Forms.PictureBox();
           this.TimerPosition = new System.Windows.Forms.Timer(this.components);
           this.pnlMask = new System.Windows.Forms.Panel();
           this.timerHideCursor = new System.Windows.Forms.Timer(this.components);
           this.btnClosePreview = new System.Windows.Forms.Button();
           this.pnlPlayer.SuspendLayout();
           ((System.ComponentModel.ISupportInitialize)(this.pbxCdgViewer)).BeginInit();
           this.pnlControl.SuspendLayout();
           ((System.ComponentModel.ISupportInitialize)(this.pnlLeft)).BeginInit();
           ((System.ComponentModel.ISupportInitialize)(this.pnlRight)).BeginInit();
           ((System.ComponentModel.ISupportInitialize)(this.pnlFill)).BeginInit();
           ((System.ComponentModel.ISupportInitialize)(this.pnlCenter)).BeginInit();
           this.SuspendLayout();
           // 
           // pnlPlayer
           // 
           this.pnlPlayer.BackColor = System.Drawing.Color.Black;
           resources.ApplyResources(this.pnlPlayer, "pnlPlayer");
           this.pnlPlayer.CausesValidation = false;
           this.pnlPlayer.Controls.Add(this.pbxCdgViewer);
           this.pnlPlayer.Controls.Add(this.elementHost1);
           this.pnlPlayer.Name = "pnlPlayer";
           this.pnlPlayer.MouseClick += new System.Windows.Forms.MouseEventHandler(this.pnlPlayer_MouseClick);
           this.pnlPlayer.MouseDoubleClick += new System.Windows.Forms.MouseEventHandler(this.pnlPlayer_MouseDoubleClick);
           this.pnlPlayer.MouseDown += new System.Windows.Forms.MouseEventHandler(this.pnlPlayer_MouseDown);
           this.pnlPlayer.MouseMove += new System.Windows.Forms.MouseEventHandler(this.pnlPlayer_MouseMove);
           this.pnlPlayer.MouseUp += new System.Windows.Forms.MouseEventHandler(this.pnlPlayer_MouseUp);
           // 
           // pbxCdgViewer
           // 
           this.pbxCdgViewer.BackColor = System.Drawing.Color.Black;
           resources.ApplyResources(this.pbxCdgViewer, "pbxCdgViewer");
           this.pbxCdgViewer.Name = "pbxCdgViewer";
           this.pbxCdgViewer.TabStop = false;
           // 
           // elementHost1
           // 
           resources.ApplyResources(this.elementHost1, "elementHost1");
           this.elementHost1.Name = "elementHost1";
           this.elementHost1.Child = this.lrcViewer1;
           // 
           // TimerVista
           // 
           this.TimerVista.Interval = 250;
           this.TimerVista.Tick += new System.EventHandler(this.TimerVista_Tick);
           // 
           // pnlControl
           // 
           this.pnlControl.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(27)))), ((int)(((byte)(29)))), ((int)(((byte)(41)))));
           this.pnlControl.Controls.Add(this.btnPlay);
           this.pnlControl.Controls.Add(this.btnPause);
           this.pnlControl.Controls.Add(this.trackPosition);
           this.pnlControl.Controls.Add(this.BTN_Open);
           this.pnlControl.Controls.Add(this.BTN_Stop);
           this.pnlControl.Controls.Add(this.btnMuteOff);
           this.pnlControl.Controls.Add(this.tbrVolume);
           this.pnlControl.Controls.Add(this.BTN_FullScreen);
           this.pnlControl.Controls.Add(this.lblDurationTime);
           this.pnlControl.Controls.Add(this.lblCurrentTime);
           this.pnlControl.Controls.Add(this.pnlLeft);
           this.pnlControl.Controls.Add(this.pnlRight);
           this.pnlControl.Controls.Add(this.pnlFill);
           this.pnlControl.Controls.Add(this.BTN_Mute_On);
           this.pnlControl.Controls.Add(this.pnlCenter);
           resources.ApplyResources(this.pnlControl, "pnlControl");
           this.pnlControl.Name = "pnlControl";
           // 
           // btnPlay
           // 
           resources.ApplyResources(this.btnPlay, "btnPlay");
           this.btnPlay.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(27)))), ((int)(((byte)(29)))), ((int)(((byte)(41)))));
           this.btnPlay.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(1)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
           this.btnPlay.FlatAppearance.BorderSize = 0;
           this.btnPlay.FlatAppearance.MouseDownBackColor = System.Drawing.Color.Transparent;
           this.btnPlay.FlatAppearance.MouseOverBackColor = System.Drawing.Color.Transparent;
           this.btnPlay.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(134)))), ((int)(((byte)(153)))), ((int)(((byte)(190)))));
           this.btnPlay.Name = "btnPlay";
           this.btnPlay.Resource = "btnPlay";
           this.btnPlay.Tag = "BTN_Play";
           this.btnPlay.UseVisualStyleBackColor = true;
           this.btnPlay.Click += new System.EventHandler(this.btnPlay_Click);
           // 
           // btnPause
           // 
           resources.ApplyResources(this.btnPause, "btnPause");
           this.btnPause.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(27)))), ((int)(((byte)(29)))), ((int)(((byte)(41)))));
           this.btnPause.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(1)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
           this.btnPause.FlatAppearance.BorderSize = 0;
           this.btnPause.FlatAppearance.MouseDownBackColor = System.Drawing.Color.Transparent;
           this.btnPause.FlatAppearance.MouseOverBackColor = System.Drawing.Color.Transparent;
           this.btnPause.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(134)))), ((int)(((byte)(153)))), ((int)(((byte)(190)))));
           this.btnPause.Name = "btnPause";
           this.btnPause.Resource = "btnPause";
           this.btnPause.Tag = "BTN_Pause";
           this.btnPause.UseVisualStyleBackColor = true;
           this.btnPause.Click += new System.EventHandler(this.btnPause_Click);
           // 
           // trackPosition
           // 
           resources.ApplyResources(this.trackPosition, "trackPosition");
           this.trackPosition.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(27)))), ((int)(((byte)(29)))), ((int)(((byte)(41)))));
           this.trackPosition.BackgroundImage = global::OkeOke.ZMPlayer.Properties.Resources.movie_track_back;
           this.trackPosition.Maximum = 100D;
           this.trackPosition.Minimum = 0D;
           this.trackPosition.MinimumSize = new System.Drawing.Size(14, 9);
           this.trackPosition.Name = "trackPosition";
           this.trackPosition.Value = 50D;
           this.trackPosition.ValueType = OkeOke.ZMPlayer.VISTA_Track.ShownValueType.Time;
           this.trackPosition.ValueChanged += new System.EventHandler(this.trackPosition_ValueChanged);
           // 
           // BTN_Open
           // 
           resources.ApplyResources(this.BTN_Open, "BTN_Open");
           this.BTN_Open.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(27)))), ((int)(((byte)(29)))), ((int)(((byte)(41)))));
           this.BTN_Open.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(1)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
           this.BTN_Open.FlatAppearance.BorderSize = 0;
           this.BTN_Open.FlatAppearance.MouseDownBackColor = System.Drawing.Color.Transparent;
           this.BTN_Open.FlatAppearance.MouseOverBackColor = System.Drawing.Color.Transparent;
           this.BTN_Open.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(134)))), ((int)(((byte)(153)))), ((int)(((byte)(190)))));
           this.BTN_Open.Name = "BTN_Open";
           this.BTN_Open.Resource = "BTN_Open";
           this.BTN_Open.Tag = "BTN_Open";
           this.BTN_Open.UseVisualStyleBackColor = true;
           this.BTN_Open.Click += new System.EventHandler(this.btnOpen_Click);
           // 
           // BTN_Stop
           // 
           this.BTN_Stop.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(27)))), ((int)(((byte)(29)))), ((int)(((byte)(41)))));
           resources.ApplyResources(this.BTN_Stop, "BTN_Stop");
           this.BTN_Stop.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(1)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
           this.BTN_Stop.FlatAppearance.BorderSize = 0;
           this.BTN_Stop.FlatAppearance.MouseDownBackColor = System.Drawing.Color.Transparent;
           this.BTN_Stop.FlatAppearance.MouseOverBackColor = System.Drawing.Color.Transparent;
           this.BTN_Stop.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(134)))), ((int)(((byte)(153)))), ((int)(((byte)(190)))));
           this.BTN_Stop.Name = "BTN_Stop";
           this.BTN_Stop.Resource = "BTN_Stop";
           this.BTN_Stop.Tag = "BTN_Stop";
           this.BTN_Stop.UseVisualStyleBackColor = true;
           this.BTN_Stop.Click += new System.EventHandler(this.btnQuit_Click);
           // 
           // btnMuteOff
           // 
           resources.ApplyResources(this.btnMuteOff, "btnMuteOff");
           this.btnMuteOff.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(27)))), ((int)(((byte)(29)))), ((int)(((byte)(41)))));
           this.btnMuteOff.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(1)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
           this.btnMuteOff.FlatAppearance.BorderSize = 0;
           this.btnMuteOff.FlatAppearance.MouseDownBackColor = System.Drawing.Color.Transparent;
           this.btnMuteOff.FlatAppearance.MouseOverBackColor = System.Drawing.Color.Transparent;
           this.btnMuteOff.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(134)))), ((int)(((byte)(153)))), ((int)(((byte)(190)))));
           this.btnMuteOff.Name = "btnMuteOff";
           this.btnMuteOff.Resource = "BTN_Mute_On";
           this.btnMuteOff.Tag = "BTN_Mute_On";
           this.btnMuteOff.UseVisualStyleBackColor = true;
           this.btnMuteOff.Click += new System.EventHandler(this.btnMuteOff_Click);
           // 
           // tbrVolume
           // 
           resources.ApplyResources(this.tbrVolume, "tbrVolume");
           this.tbrVolume.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(27)))), ((int)(((byte)(29)))), ((int)(((byte)(41)))));
           this.tbrVolume.BackgroundImage = global::OkeOke.ZMPlayer.Properties.Resources.sound_track_back;
           this.tbrVolume.Maximum = 100D;
           this.tbrVolume.Minimum = 0D;
           this.tbrVolume.MinimumSize = new System.Drawing.Size(14, 9);
           this.tbrVolume.Name = "tbrVolume";
           this.tbrVolume.Value = 50D;
           this.tbrVolume.ValueType = OkeOke.ZMPlayer.VISTA_Track.ShownValueType.Integer;
           this.tbrVolume.ValueChanged += new System.EventHandler(this.tbrVolume_ValueChanged);
           // 
           // BTN_FullScreen
           // 
           resources.ApplyResources(this.BTN_FullScreen, "BTN_FullScreen");
           this.BTN_FullScreen.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(27)))), ((int)(((byte)(29)))), ((int)(((byte)(41)))));
           this.BTN_FullScreen.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(1)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
           this.BTN_FullScreen.FlatAppearance.BorderSize = 0;
           this.BTN_FullScreen.FlatAppearance.MouseDownBackColor = System.Drawing.Color.Transparent;
           this.BTN_FullScreen.FlatAppearance.MouseOverBackColor = System.Drawing.Color.Transparent;
           this.BTN_FullScreen.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(134)))), ((int)(((byte)(153)))), ((int)(((byte)(190)))));
           this.BTN_FullScreen.Name = "BTN_FullScreen";
           this.BTN_FullScreen.Resource = "BTN_FullScreen";
           this.BTN_FullScreen.Tag = "BTN_FullScreen";
           this.BTN_FullScreen.UseVisualStyleBackColor = true;
           this.BTN_FullScreen.Click += new System.EventHandler(this.btnFullscreen_Click);
           // 
           // lblDurationTime
           // 
           resources.ApplyResources(this.lblDurationTime, "lblDurationTime");
           this.lblDurationTime.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(18)))), ((int)(((byte)(18)))), ((int)(((byte)(18)))));
           this.lblDurationTime.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
           this.lblDurationTime.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(134)))), ((int)(((byte)(153)))), ((int)(((byte)(190)))));
           this.lblDurationTime.Name = "lblDurationTime";
           // 
           // lblCurrentTime
           // 
           resources.ApplyResources(this.lblCurrentTime, "lblCurrentTime");
           this.lblCurrentTime.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(18)))), ((int)(((byte)(18)))), ((int)(((byte)(18)))));
           this.lblCurrentTime.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
           this.lblCurrentTime.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(134)))), ((int)(((byte)(153)))), ((int)(((byte)(190)))));
           this.lblCurrentTime.Name = "lblCurrentTime";
           // 
           // pnlLeft
           // 
           this.pnlLeft.BackgroundImage = global::OkeOke.ZMPlayer.Properties.Resources.PANEL_Left;
           resources.ApplyResources(this.pnlLeft, "pnlLeft");
           this.pnlLeft.Name = "pnlLeft";
           this.pnlLeft.TabStop = false;
           // 
           // pnlRight
           // 
           resources.ApplyResources(this.pnlRight, "pnlRight");
           this.pnlRight.BackgroundImage = global::OkeOke.ZMPlayer.Properties.Resources.PANEL_Right;
           this.pnlRight.Name = "pnlRight";
           this.pnlRight.TabStop = false;
           // 
           // pnlFill
           // 
           resources.ApplyResources(this.pnlFill, "pnlFill");
           this.pnlFill.BackgroundImage = global::OkeOke.ZMPlayer.Properties.Resources.PANEL_Fill;
           this.pnlFill.Name = "pnlFill";
           this.pnlFill.TabStop = false;
           // 
           // BTN_Mute_On
           // 
           resources.ApplyResources(this.BTN_Mute_On, "BTN_Mute_On");
           this.BTN_Mute_On.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(27)))), ((int)(((byte)(29)))), ((int)(((byte)(41)))));
           this.BTN_Mute_On.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(1)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
           this.BTN_Mute_On.FlatAppearance.BorderSize = 0;
           this.BTN_Mute_On.FlatAppearance.MouseDownBackColor = System.Drawing.Color.Transparent;
           this.BTN_Mute_On.FlatAppearance.MouseOverBackColor = System.Drawing.Color.Transparent;
           this.BTN_Mute_On.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(134)))), ((int)(((byte)(153)))), ((int)(((byte)(190)))));
           this.BTN_Mute_On.Name = "BTN_Mute_On";
           this.BTN_Mute_On.Resource = "BTN_Mute_Off";
           this.BTN_Mute_On.Tag = "BTN_Mute_Off";
           this.BTN_Mute_On.UseVisualStyleBackColor = true;
           this.BTN_Mute_On.Click += new System.EventHandler(this.btnMuteOn_Click);
           // 
           // pnlCenter
           // 
           resources.ApplyResources(this.pnlCenter, "pnlCenter");
           this.pnlCenter.BackgroundImage = global::OkeOke.ZMPlayer.Properties.Resources.PANEL_Center;
           this.pnlCenter.Name = "pnlCenter";
           this.pnlCenter.TabStop = false;
           // 
           // TimerPosition
           // 
           this.TimerPosition.Interval = 200;
           this.TimerPosition.Tick += new System.EventHandler(this.TimerPosition_Tick);
           // 
           // pnlMask
           // 
           this.pnlMask.BackColor = System.Drawing.Color.Transparent;
           resources.ApplyResources(this.pnlMask, "pnlMask");
           this.pnlMask.CausesValidation = false;
           this.pnlMask.ForeColor = System.Drawing.Color.Transparent;
           this.pnlMask.Name = "pnlMask";
           this.pnlMask.MouseDoubleClick += new System.Windows.Forms.MouseEventHandler(this.pnlPlayer_MouseDoubleClick);
           this.pnlMask.MouseDown += new System.Windows.Forms.MouseEventHandler(this.pnlPlayer_MouseDown);
           this.pnlMask.MouseMove += new System.Windows.Forms.MouseEventHandler(this.pnlPlayer_MouseMove);
           this.pnlMask.MouseUp += new System.Windows.Forms.MouseEventHandler(this.pnlPlayer_MouseUp);
           // 
           // timerHideCursor
           // 
           this.timerHideCursor.Interval = 3000;
           this.timerHideCursor.Tick += new System.EventHandler(this.timerHideCursor_Tick);
           // 
           // btnClosePreview
           // 
           this.btnClosePreview.BackgroundImage = global::OkeOke.ZMPlayer.Properties.Resources.DeleteImage;
           resources.ApplyResources(this.btnClosePreview, "btnClosePreview");
           this.btnClosePreview.Name = "btnClosePreview";
           this.btnClosePreview.UseVisualStyleBackColor = true;
           this.btnClosePreview.Click += new System.EventHandler(this.btnClosePreview_Click);
           // 
           // WinFormMPlayer
           // 
           resources.ApplyResources(this, "$this");
           this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
           this.AutoValidate = System.Windows.Forms.AutoValidate.EnableAllowFocusChange;
           this.BackColor = System.Drawing.Color.Black;
           this.Controls.Add(this.pnlPlayer);
           this.Controls.Add(this.pnlControl);
           this.Controls.Add(this.pnlMask);
           this.DoubleBuffered = true;
           this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.None;
           this.KeyPreview = true;
           this.Name = "WinFormMPlayer";
           this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.WinFormMPlayer_FormClosing);
           this.LocationChanged += new System.EventHandler(this.WinFormMPlayer_LocationChanged);
           this.MouseClick += new System.Windows.Forms.MouseEventHandler(this.pnlPlayer_MouseClick);
           this.MouseDown += new System.Windows.Forms.MouseEventHandler(this.pnlPlayer_MouseDown);
           this.Resize += new System.EventHandler(this.WinFormMPlayer_Resize);
           this.pnlPlayer.ResumeLayout(false);
           ((System.ComponentModel.ISupportInitialize)(this.pbxCdgViewer)).EndInit();
           this.pnlControl.ResumeLayout(false);
           ((System.ComponentModel.ISupportInitialize)(this.pnlLeft)).EndInit();
           ((System.ComponentModel.ISupportInitialize)(this.pnlRight)).EndInit();
           ((System.ComponentModel.ISupportInitialize)(this.pnlFill)).EndInit();
           ((System.ComponentModel.ISupportInitialize)(this.pnlCenter)).EndInit();
           this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.Panel pnlPlayer;
        private System.Windows.Forms.Timer TimerVista;
        private System.Windows.Forms.Panel pnlControl;
        private SkinButton BTN_Mute_On;
        private SkinButton BTN_Stop;
        private SkinButton btnPlay;
        private SkinButton btnMuteOff;
        private VISTA_Track tbrVolume;
        private VISTA_Track trackPosition;
        private SkinButton BTN_FullScreen;
        private SkinButton btnPause;
        private System.Windows.Forms.Label lblDurationTime;
        private System.Windows.Forms.Label lblCurrentTime;
        private System.Windows.Forms.PictureBox pnlLeft;
        private System.Windows.Forms.PictureBox pnlCenter;
        private System.Windows.Forms.PictureBox pnlRight;
        private System.Windows.Forms.PictureBox pnlFill;
        private SkinButton BTN_Open;
        private System.Windows.Forms.Timer TimerPosition;
        private System.Windows.Forms.Panel pnlMask;
        private System.Windows.Forms.Timer timerHideCursor;
        private System.Windows.Forms.Button btnClosePreview;
        private System.Windows.Forms.Integration.ElementHost elementHost1;
        private LRCViewer lrcViewer1;
        private System.Windows.Forms.PictureBox pbxCdgViewer;
    }
}