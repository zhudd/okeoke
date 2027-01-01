using System;
using System.Collections.Generic;
using System.Linq;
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
using DShowNET;
using Microsoft.Win32;
using DShowNET.Device;
using System.Runtime.InteropServices;
using System.Windows.Interop;
using System.Collections;
using DirectX.Capture;
using System.Diagnostics;

namespace CaptureWPF
{
   /// <summary>
   /// Interaction logic for MainWindow.xaml
   /// </summary>
   public partial class MainWindow : Window
   {
      /// <summary> flag to detect first Form appearance </summary>
      private bool firstActive;
      /// <summary> file name for AVI. </summary>
      private string fileName;

      /// <summary> list of installed video devices. </summary>
      private ArrayList capDevices;

      /// <summary> base filter of the actually used video devices. </summary>
      private IBaseFilter capFilter;

      /// <summary> graph builder interface. </summary>
      private IGraphBuilder graphBuilder;

      /// <summary> capture graph builder interface. </summary>
      private ICaptureGraphBuilder2 capGraph;

      /// <summary> video window interface. </summary>
      private IVideoWindow videoWin;

      /// <summary> control interface. </summary>
      private IMediaControl mediaCtrl;

      /// <summary> event interface. </summary>
      private IMediaEventEx mediaEvt = null;

      private const int WM_GRAPHNOTIFY = 0x00008001;	// message from graph

      private const int WS_CHILD = 0x40000000;	// attributes for video window
      private const int WS_CLIPCHILDREN = 0x02000000;
      private const int WS_CLIPSIBLINGS = 0x04000000;

#if DEBUG
      private int rotCookie = 0;
#endif

      WindowInteropHelper helper;

      Filter VideoCompressor;
      IBaseFilter videoCompressorFilter;
      private Filters filters = new Filters();

      private System.Windows.Forms.Panel videoPanel;

      public MainWindow()
      {
         InitializeComponent();

         this.Activated += new EventHandler(MainWindow_Activated);
         this.Closing += new System.ComponentModel.CancelEventHandler(MainWindow_Closing);

         this.SizeChanged += new SizeChangedEventHandler(MainWindow_SizeChanged);

         videoPanel = new System.Windows.Forms.Panel();
         winformHost.Child = videoPanel;
      }

      void MainWindow_SizeChanged(object sender, SizeChangedEventArgs e)
      {
         winformHost.Height = e.NewSize.Height;
         winformHost.Width = e.NewSize.Width;
      }

      void MainWindow_Closing(object sender, System.ComponentModel.CancelEventArgs e)
      {
         CloseInterfaces();
      }

      void MainWindow_Activated(object sender, EventArgs e)
      {
         if (firstActive)
            return;
         firstActive = true;

         helper = new WindowInteropHelper(this);

         HwndSource.FromHwnd(helper.Handle).AddHook(new HwndSourceHook(WindowProc));

         foreach (Filter compressor in filters.VideoCompressors)
         {
            Debug.WriteLine(compressor.Name);

            //if (compressor.Name.Contains("WebM VP8"))
            //   VideoCompressor = compressor;

            if (compressor.Name.Contains("Microsoft Video 1"))
               VideoCompressor = compressor;

            //if (compressor.Name.Contains("WMVideo8"))
            //   VideoCompressor = compressor;

            //if (compressor.Name.Contains("WMVideo9"))
            //   VideoCompressor = compressor;
         }

         //VideoCompressor = filters.VideoCompressors[10];

         if (!DsUtils.IsCorrectDirectXVersion())
         {
            MessageBox.Show("DirectX 8.1 NOT installed!", "DirectShow.NET", MessageBoxButton.OK, MessageBoxImage.Stop);
            this.Close(); return;
         }

         if (!DsDev.GetDevicesOfCat(FilterCategory.VideoInputDevice, out capDevices))
         {
            MessageBox.Show("No video capture devices found!", "DirectShow.NET", MessageBoxButton.OK, MessageBoxImage.Stop);
            this.Close(); return;
         }

         //SaveFileDialog sd = new SaveFileDialog();
         //sd.FileName = @"CaptureNET.avi";
         //sd.Title = "Save Video Stream as...";
         //sd.Filter = "Video file (*.avi)|*.avi";
         //sd.FilterIndex = 1;
         //if (sd.ShowDialog() != true)
         //{ this.Close(); return; }
         //fileName = sd.FileName;

         fileName = string.Format(@"d:\{0}.avi", System.IO.Path.GetRandomFileName());

         DsDevice dev = null;
         if (capDevices.Count == 1)
            dev = capDevices[0] as DsDevice;
         else
         {
            //DeviceSelector selector = new DeviceSelector(capDevices);
            //selector.ShowDialog(this);
            //dev = selector.SelectedDevice;

            //throw new Exception();
            dev = capDevices[0] as DsDevice;
         }

         if (dev == null)
         {
            this.Close(); return;
         }

         if (!StartupVideo(dev.Mon))
            this.Close();

         this.Title = "- capturing -";
      }

      /// <summary> start all the interfaces, graphs and preview window. </summary>
      bool StartupVideo(UCOMIMoniker mon)
      {
         int hr;
         try
         {
            if (!CreateCaptureDevice(mon))
               return false;

            if (!GetInterfaces())
               return false;

            if (!SetupGraph())
               return false;

            if (!SetupVideoWindow())
               return false;

#if DEBUG
            DsROT.AddGraphToRot(graphBuilder, out rotCookie);		// graphBuilder capGraph
#endif

            hr = mediaCtrl.Run();
            if (hr < 0)
               Marshal.ThrowExceptionForHR(hr);
            return true;
         }
         catch (Exception ee)
         {
            MessageBox.Show("Could not start video stream\r\n" + ee.Message, "DirectShow.NET", MessageBoxButton.OK, MessageBoxImage.Stop);
            return false;
         }
      }


      /// <summary> build the capture graph. </summary>
      bool SetupGraph()
      {
         int hr;
         IBaseFilter mux = null;
         IFileSinkFilter sink = null;

         Guid cat;
         Guid med;

         try
         {
            hr = capGraph.SetFiltergraph(graphBuilder);
            if (hr < 0)
               Marshal.ThrowExceptionForHR(hr);

            hr = graphBuilder.AddFilter(capFilter, "Ds.NET Video Capture Device");
            if (hr < 0)
               Marshal.ThrowExceptionForHR(hr);
                        
            // Get the video compressor and add it to the filter graph
            if (VideoCompressor != null)
            {
               videoCompressorFilter = (IBaseFilter)Marshal.BindToMoniker(VideoCompressor.MonikerString);
               hr = graphBuilder.AddFilter(videoCompressorFilter, "Video Compressor");
               if (hr < 0) Marshal.ThrowExceptionForHR(hr);
            }

            //DsUtils.ShowCapPinDialog(capGraph, capFilter, helper.Handle);

            Guid sub = MediaSubType.Avi;
            hr = capGraph.SetOutputFileName(ref sub, fileName, out mux, out sink);
            if (hr < 0)
               Marshal.ThrowExceptionForHR(hr);
            
            cat = PinCategory.Capture;
            med = MediaType.Video;
            hr = capGraph.RenderStream(ref cat, ref med, capFilter, videoCompressorFilter, mux); // stream to file 
            if (hr < 0)
               Marshal.ThrowExceptionForHR(hr);

            cat = PinCategory.Preview;
            med = MediaType.Video;
            hr = capGraph.RenderStream(ref cat, ref med, capFilter, null, null); // preview window
            if (hr < 0)
               Marshal.ThrowExceptionForHR(hr);

            return true;
         }
         catch (Exception ee)
         {
            MessageBox.Show("Could not setup graph\r\n" + ee.Message, "DirectShow.NET", MessageBoxButton.OK, MessageBoxImage.Stop);
            return false;
         }
         finally
         {
            if (mux != null)
               Marshal.ReleaseComObject(mux); mux = null;
            if (sink != null)
               Marshal.ReleaseComObject(sink); sink = null;
         }
      }


      /// <summary> create the used COM components and get the interfaces. </summary>
      bool GetInterfaces()
      {
         Type comType = null;
         object comObj = null;
         try
         {
            comType = Type.GetTypeFromCLSID(Clsid.FilterGraph);
            if (comType == null)
               throw new NotImplementedException(@"DirectShow FilterGraph not installed/registered!");
            comObj = Activator.CreateInstance(comType);
            graphBuilder = (IGraphBuilder)comObj; comObj = null;

            Guid clsid = Clsid.CaptureGraphBuilder2;
            Guid riid = typeof(ICaptureGraphBuilder2).GUID;
            comObj = DsBugWO.CreateDsInstance(ref clsid, ref riid);
            capGraph = (ICaptureGraphBuilder2)comObj; comObj = null;

            mediaCtrl = (IMediaControl)graphBuilder;
            videoWin = (IVideoWindow)graphBuilder;
            mediaEvt = (IMediaEventEx)graphBuilder;
            return true;
         }
         catch (Exception ee)
         {
            MessageBox.Show("Could not get interfaces\r\n" + ee.Message, "DirectShow.NET", MessageBoxButton.OK, MessageBoxImage.Stop);
            return false;
         }
         finally
         {
            if (comObj != null)
               Marshal.ReleaseComObject(comObj); comObj = null;
         }
      }


      /// <summary> create the user selected capture device. </summary>
      bool CreateCaptureDevice(UCOMIMoniker mon)
      {
         object capObj = null;
         try
         {
            Guid gbf = typeof(IBaseFilter).GUID;
            mon.BindToObject(null, null, ref gbf, out capObj);
            capFilter = (IBaseFilter)capObj; capObj = null;
            return true;
         }
         catch (Exception ee)
         {
            MessageBox.Show("Could not create capture device\r\n" + ee.Message, "DirectShow.NET", MessageBoxButton.OK, MessageBoxImage.Stop);
            return false;
         }
         finally
         {
            if (capObj != null)
               Marshal.ReleaseComObject(capObj); capObj = null;
         }

      }

      /// <summary> make the video preview window to show in videoPanel. </summary>
      bool SetupVideoWindow()
      {
         int hr;
         try
         {
            // Set the video window to be a child of the main window
            hr = videoWin.put_Owner(videoPanel.Handle);
            if (hr < 0)
               Marshal.ThrowExceptionForHR(hr);

            // Set video window style
            hr = videoWin.put_WindowStyle(WS_CHILD | WS_CLIPCHILDREN);
            if (hr < 0)
               Marshal.ThrowExceptionForHR(hr);

            // Use helper function to position video window in client rect of owner window
            ResizeVideoWindow();

            // Make the video window visible, now that it is properly positioned
            hr = videoWin.put_Visible(DsHlp.OATRUE);
            if (hr < 0)
               Marshal.ThrowExceptionForHR(hr);
            hr = mediaEvt.SetNotifyWindow(helper.Handle, WM_GRAPHNOTIFY, IntPtr.Zero);
            if (hr < 0)
               Marshal.ThrowExceptionForHR(hr);
            return true;
         }
         catch (Exception ee)
         {
            MessageBox.Show("Could not setup video window\r\n" + ee.Message, "DirectShow.NET", MessageBoxButton.OK, MessageBoxImage.Stop);
            return false;
         }
      }

      /// <summary> if the videoPanel is resized, adjust video preview window. </summary>
      void ResizeVideoWindow()
      {
         if (videoWin != null)
         {
            System.Drawing.Rectangle rc = videoPanel.ClientRectangle;
            videoWin.SetWindowPosition(0, 0, rc.Right, rc.Bottom);
         }
      }


      /// <summary> override window fn to handle graph events. </summary>
      //protected override void WndProc(ref Message m)
      //{
      //   if (m.Msg == WM_GRAPHNOTIFY)
      //   {
      //      if (mediaEvt != null)
      //         OnGraphNotify();
      //      return;
      //   }
      //   base.WndProc(ref m);
      //}

      private System.IntPtr WindowProc(
              System.IntPtr hwnd,
              int msg,
              System.IntPtr wParam,
              System.IntPtr lParam,
              ref bool handled)
      {
         switch (msg)
         {
            case 0x0024:
               if (mediaEvt != null)
               OnGraphNotify();
               break;
         }

         return (System.IntPtr)0;
      }

      /// <summary> graph event (WM_GRAPHNOTIFY) handler. </summary>
      void OnGraphNotify()
      {
         DsEvCode code;
         int p1, p2, hr = 0;
         do
         {
            hr = mediaEvt.GetEvent(out code, out p1, out p2, 0);
            if (hr < 0)
               break;
            hr = mediaEvt.FreeEventParams(code, p1, p2);
         }
         while (hr == 0);
      }


      /// <summary> do cleanup and release DirectShow. </summary>
      void CloseInterfaces()
      {
         int hr;
         try
         {
#if DEBUG
            if (rotCookie != 0)
               DsROT.RemoveGraphFromRot(ref rotCookie);
#endif

            if (mediaCtrl != null)
            {
               hr = mediaCtrl.Stop();
               mediaCtrl = null;
            }

            if (mediaEvt != null)
            {
               hr = mediaEvt.SetNotifyWindow(IntPtr.Zero, WM_GRAPHNOTIFY, IntPtr.Zero);
               mediaEvt = null;
            }

            if (videoWin != null)
            {
               hr = videoWin.put_Visible(DsHlp.OAFALSE);
               hr = videoWin.put_Owner(IntPtr.Zero);
               videoWin = null;
            }

            if (capGraph != null)
               Marshal.ReleaseComObject(capGraph); capGraph = null;

            if (graphBuilder != null)
               Marshal.ReleaseComObject(graphBuilder); graphBuilder = null;

            if (capFilter != null)
               Marshal.ReleaseComObject(capFilter); capFilter = null;

            if (capDevices != null)
            {
               foreach (DsDevice d in capDevices)
                  d.Dispose();
               capDevices = null;
            }
         }
         catch (Exception)
         { }
      }
   }
}
