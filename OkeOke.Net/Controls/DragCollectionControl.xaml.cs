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
using OkeOke.Common.Data;

namespace OkeOke.Net.Controls
{
   /// <summary>
   /// Interaction logic for DragCollectionControl.xaml
   /// </summary>
   public partial class DragCollectionControl : UserControl
   {
      public DragCollectionControl(List<KTV> ktvs)
      {
         List<string> names = new List<string>();
         ktvs.ForEach(k => names.Add(k.SongName));
         DefaultCtor(names);
      }

      public DragCollectionControl(List<MediaClip> mediaClips)
      {
         List<string> names = new List<string>();
         mediaClips.ForEach(k => names.Add(k.Name));
         DefaultCtor(names);
      }

      public DragCollectionControl(List<MyPerformance> myPerforms)
      {
         List<string> names = new List<string>();
         myPerforms.ForEach(k => names.Add(string.Format("{0} - {1}", System.IO.Path.GetFileNameWithoutExtension(k.Path), k.Oker.Name)));
         DefaultCtor(names);
      }

      public DragCollectionControl(List<PlayItem> playItems)
      {
         List<string> names = new List<string>();
         foreach (PlayItem item in playItems)
         {
            string name = "";
            if (item.KTV != null && item.KTV.SingerID != null)
            {
               Singer s = StaticAccessor.OkeDBAccessor.FindSingerByID(StaticAccessor.OkeDBAccessor.Database, item.KTV.SingerID.Value);
               if (s != null)
                  name = s.Name + " - ";
            }
            name += item.Name;
            names.Add(name);
         }
         DefaultCtor(names);
      }

      public void DefaultCtor(List<string> names)
      {
         InitializeComponent();

         Part_Panel.Children.Clear();
         foreach (string name in names)
         {
            TextBlock txt = new TextBlock();
            txt.Text = name;
            txt.Margin = new Thickness(2);
            Part_Panel.Children.Add(txt);
         }
         this.Measure(new Size(500, 500));
      }

      public DragCollectionControl()
      {
         InitializeComponent();
      }
   }
}
