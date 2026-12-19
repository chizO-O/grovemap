using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows.Forms;

namespace iMPrints.WinForms.Services
{
    /// <summary>Declarative description of a DataGridView text column.</summary>
    public sealed class GridColumn
    {
        public string Name { get; set; }
        public string HeaderText { get; set; }
        public string DataPropertyName { get; set; }
        public int Width { get; set; }
        public bool Fill { get; set; }

        public GridColumn(string name, string headerText, string dataPropertyName)
        {
            Name = name;
            HeaderText = headerText;
            DataPropertyName = dataPropertyName ?? name;
            Width = 120;
            Fill = true;
        }
    }

    /// <summary>
    /// Bullet-proof DataGridView helpers.
    ///
    /// Root cause of "No row can be added to a DataGridView control that does not have columns":
    /// the grid was put into manual mode (AutoGenerateColumns = false, or columns were cleared)
    /// and then code called Rows.Add(...) before any column existed.
    ///
    /// Rule enforced here: a grid either binds a list (columns are generated/validated first) or
    /// has its columns created explicitly through EnsureColumns before any row is added.
    /// </summary>
    public static class GridHelper
    {
        /// <summary>
        /// Creates any missing columns and updates the existing ones. Always safe to call repeatedly,
        /// and always leaves the grid with at least one column before rows are added.
        /// </summary>
        public static void EnsureColumns(DataGridView grid, params GridColumn[] columns)
        {
            if (grid == null) throw new ArgumentNullException("grid");
            if (columns == null || columns.Length == 0) return;

            grid.AutoGenerateColumns = false;

            foreach (var spec in columns)
            {
                if (spec == null || string.IsNullOrWhiteSpace(spec.Name))
                    throw new ArgumentException("Every DataGridView column must have a Name.", "columns");

                DataGridViewColumn column = grid.Columns[spec.Name];
                if (column == null)
                {
                    column = new DataGridViewTextBoxColumn { Name = spec.Name };
                    grid.Columns.Add(column);
                }

                column.HeaderText = string.IsNullOrEmpty(spec.HeaderText) ? spec.Name : spec.HeaderText;
                column.DataPropertyName = string.IsNullOrEmpty(spec.DataPropertyName) ? spec.Name : spec.DataPropertyName;
                column.SortMode = DataGridViewColumnSortMode.Automatic;

                if (spec.Fill)
                {
                    column.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
                    column.FillWeight = 100F;
                }
                else
                {
                    column.AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
                    column.Width = spec.Width > 0 ? spec.Width : 120;
                }
            }
        }

        /// <summary>
        /// Binds a list to a grid. If the grid has no columns yet it lets WinForms generate them
        /// from the item type (columns are always created before the first row is painted).
        /// </summary>
        public static void BindList<T>(DataGridView grid, IList<T> items)
        {
            if (grid == null) throw new ArgumentNullException("grid");

            if (grid.Columns.Count == 0)
                grid.AutoGenerateColumns = true;

            grid.DataSource = new BindingList<T>(items ?? new List<T>());
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.ReadOnly = true;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.MultiSelect = false;
            grid.ClearSelection();
        }

        /// <summary>
        /// Clears rows only when the grid is able to hold rows. Prevents the InvalidOperationException
        /// when a designer grid was reset to zero columns.
        /// </summary>
        public static bool TryClear(DataGridView grid)
        {
            if (grid == null) return false;

            if (grid.DataSource != null)
            {
                grid.DataSource = null;
                return true;
            }

            if (grid.Columns.Count == 0) return false;
            grid.Rows.Clear();
            return true;
        }
    }
}
