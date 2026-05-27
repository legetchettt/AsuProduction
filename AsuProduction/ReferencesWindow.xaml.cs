using AsuProduction.Data;
using AsuProduction.Models;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace AsuProduction
{
    public partial class ReferencesWindow : Window
    {
        private AppDbContext _db = new AppDbContext();

        public ReferencesWindow()
        {
            InitializeComponent();
            Loaded += (s, e) => LoadAll();
        }

        private void LoadAll()
        {
            _db = new AppDbContext();
            MachinesGrid.ItemsSource = _db.MachineModels.ToList();
            EquipTypesGrid.ItemsSource = _db.EquipmentTypes.ToList();
            MaterialsGrid.ItemsSource = _db.MaterialRefs.ToList();
        }

        private void AddMachine_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(MachineNameBox.Text)) return;
            double.TryParse(MachineCapacityBox.Text.Replace(",", "."),
                System.Globalization.NumberStyles.Any,
                System.Globalization.CultureInfo.InvariantCulture,
                out double capacity);

            _db = new AppDbContext();
            _db.MachineModels.Add(new MachineModel
            {
                Name = MachineNameBox.Text.Trim(),
                Brand = MachineBrandBox.Text.Trim(),
                LoadCapacity = capacity
            });
            _db.SaveChanges();
            MachineNameBox.Clear();
            MachineBrandBox.Clear();
            MachineCapacityBox.Clear();
            LoadAll();
        }

        private void DeleteMachine_Click(object sender, RoutedEventArgs e)
        {
            if (MachinesGrid.SelectedItem is MachineModel m)
            {
                _db = new AppDbContext();
                var toDelete = _db.MachineModels.Find(m.Id);
                if (toDelete != null) { _db.MachineModels.Remove(toDelete); _db.SaveChanges(); }
                LoadAll();
            }
        }

        private void AddEquipType_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(EquipNameBox.Text)) return;
            _db = new AppDbContext();
            _db.EquipmentTypes.Add(new EquipmentTypeRef
            {
                Name = EquipNameBox.Text.Trim(),
                DefaultWorkCenter = EquipWorkCenterBox.Text.Trim()
            });
            _db.SaveChanges();
            EquipNameBox.Clear();
            EquipWorkCenterBox.Clear();
            LoadAll();
        }

        private void DeleteEquipType_Click(object sender, RoutedEventArgs e)
        {
            if (EquipTypesGrid.SelectedItem is EquipmentTypeRef eq)
            {
                _db = new AppDbContext();
                var toDelete = _db.EquipmentTypes.Find(eq.Id);
                if (toDelete != null) { _db.EquipmentTypes.Remove(toDelete); _db.SaveChanges(); }
                LoadAll();
            }
        }
        // ===== Машины =====
        private void ShowAddMachinePanel_Click(object sender, RoutedEventArgs e)
        {
            MachineFormPanel.Visibility = Visibility.Visible;
            MachineFormCol.Width = new GridLength(240);
        }
        private void HideMachinePanel_Click(object sender, RoutedEventArgs e)
        {
            MachineFormPanel.Visibility = Visibility.Collapsed;
            MachineFormCol.Width = new GridLength(0);
            MachineNameBox.Clear(); MachineBrandBox.Clear(); MachineCapacityBox.Clear();
        }

        // ===== Оборудование =====
        private void ShowAddEquipPanel_Click(object sender, RoutedEventArgs e)
        {
            EquipFormPanel.Visibility = Visibility.Visible;
            EquipFormCol.Width = new GridLength(240);
        }
        private void HideEquipPanel_Click(object sender, RoutedEventArgs e)
        {
            EquipFormPanel.Visibility = Visibility.Collapsed;
            EquipFormCol.Width = new GridLength(0);
            EquipNameBox.Clear(); EquipWorkCenterBox.Clear();
        }

        // ===== Материалы =====
        private void ShowAddMatPanel_Click(object sender, RoutedEventArgs e)
        {
            MatFormPanel.Visibility = Visibility.Visible;
            MatFormCol.Width = new GridLength(240);
        }
        private void HideMatPanel_Click(object sender, RoutedEventArgs e)
        {
            MatFormPanel.Visibility = Visibility.Collapsed;
            MatFormCol.Width = new GridLength(0);
            MatCodeBox.Clear(); MatNameBox.Clear(); MatGradeBox.Clear();
        }

        private void AddMaterial_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(MatNameBox.Text)) return;
            _db = new AppDbContext();
            _db.MaterialRefs.Add(new MaterialRef
            {
                Code = MatCodeBox.Text.Trim(),
                Name = MatNameBox.Text.Trim(),
                SteelGrade = MatGradeBox.Text.Trim(),
                Unit = (MatUnitBox.SelectedItem as ComboBoxItem)?.Content.ToString() ?? "кг"
            });
            _db.SaveChanges();
            MatCodeBox.Clear();
            MatNameBox.Clear();
            MatGradeBox.Clear();
            LoadAll();
        }

        private void DeleteMaterial_Click(object sender, RoutedEventArgs e)
        {
            if (MaterialsGrid.SelectedItem is MaterialRef mat)
            {
                _db = new AppDbContext();
                var toDelete = _db.MaterialRefs.Find(mat.Id);
                if (toDelete != null) { _db.MaterialRefs.Remove(toDelete); _db.SaveChanges(); }
                LoadAll();
            }
        }
    }
}