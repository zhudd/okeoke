//http://www.sysknowlogy.com/2008/12/16/Insulating+Against+Grid+Row+Order+Changes+In+WPF.aspx
//Insulating against grid row order changes in WPF
//Shannon Braun

using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;

namespace OkeOke.Net.Controls
{
    /// <summary>
    /// Supports mapping a row name to the physical order of the RowDefinition.
    /// </summary>
    [MarkupExtensionReturnType(typeof(int))]
    public class RowMapTo : MarkupExtension
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="MapTo"/> class.
        /// </summary>
        public RowMapTo()
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="MapTo"/> class.
        /// </summary>
        /// <param name="rowName">Name of the row.</param>
        public RowMapTo(string rowName)
        {
            _name = rowName;
        }

        private string _name;
        /// <summary>
        /// Gets or sets the name of the element.
        /// </summary>
        /// <value>The name of the element.</value>
        public string ElementName
        {
            get { return _name; }
            set { _name = value; }
        }

        /// <summary>
        /// When implemented in a derived class, returns an object that is set as the value of the target property for this markup extension.
        /// </summary>
        /// <param name="serviceProvider">Object that can provide services for the markup extension.</param>
        /// <returns>
        /// The object value to set on the property where the extension is applied.
        /// </returns>
        public override object ProvideValue(IServiceProvider serviceProvider)
        {

            IProvideValueTarget ipvt = (IProvideValueTarget)serviceProvider.GetService(typeof(IProvideValueTarget));

            int idx = -1;
            if (ipvt != null)
            {

                FrameworkElement target = ipvt.TargetObject as FrameworkElement;
                if (target != null)
                {

                    Grid grd = target.Parent as Grid;
                    if (grd != null)
                    {
                        idx = GetRowIndex(grd);
                    }
                    else
                        throw new NullReferenceException("Grid was not found as the parent of element " + _name);
                }
            }

            return idx;

        }

        /// <summary>
        /// Gets the index of the row based on the name of the element.
        /// </summary>
        /// <param name="parent">The parent.</param>
        /// <returns></returns>
        private int GetRowIndex(Grid parent)
        {
            int idx = -1;
            if (parent != null)
            {
                RowDefinition rowDefinition = parent.FindName(_name) as RowDefinition;

                if (rowDefinition != null)
                {
                    idx = parent.RowDefinitions.IndexOf(rowDefinition);
                }
                else
                    throw new NullReferenceException("RowDefinition was not found for name " + _name);
            }

            return idx;
        }
    }
}
