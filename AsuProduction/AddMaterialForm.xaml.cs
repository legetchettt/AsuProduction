using AsuProduction.Data;
using AsuProduction.Models;
using System.Windows;
using System.Windows.Controls;

namespace AsuProduction
{
    public partial class AddMaterialForm : Window
    {
        private AppDbContext _db = new AppDbContext();
        private int _orderId;

        public AddMaterialForm(int orderId)
        {
            InitializeComponent();
            _orderId = orderId;
            UnitBox.SelectedIndex = 0;
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(MaterialNameBox.Text))
            {
                MessageBox.Show("Введите наименование материала!", "Ошибка");
                return;
            }
            if (!double.TryParse(QuantityBox.Text.Replace(",", "."),
                System.Globalization.NumberStyles.Any,
                System.Globalization.CultureInfo.InvariantCulture,
                out double qty) || qty <= 0)
            {
                MessageBox.Show("Введите корректное количество!", "Ошибка");
                return;
            }

            var material = new BillOfMaterial
            {
                OrderId = _orderId,
                MaterialName = MaterialNameBox.Text.Trim(),
                SteelGrade = (SteelGradeBox.SelectedItem as ComboBoxItem)?.Content.ToString() ?? "",
                Quantity = qty,
                Unit = (UnitBox.SelectedItem as ComboBoxItem)?.Content.ToString() ?? "кг"
            };

            _db.BillOfMaterials.Add(material);
            _db.SaveChanges();
            DialogResult = true;
            Close();
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}