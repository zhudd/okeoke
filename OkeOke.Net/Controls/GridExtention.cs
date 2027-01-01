using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Collections.ObjectModel;
using System.Windows.Controls;
using System.Windows;

namespace OkeOke.Net.Controls
{
   public static class GridExtension
   {
      public static Collection<TElement> GetElements<TElement>(this Grid grid, int row, int column)
         where TElement : UIElement
      {
         var elements = from UIElement element in grid.Children
                        where element is TElement &&
                        Grid.GetRow(element) == row &&
                        Grid.GetColumn(element) == column
                        select element as TElement;
         return new Collection<TElement>(elements.ToList());
      }
   }
}
