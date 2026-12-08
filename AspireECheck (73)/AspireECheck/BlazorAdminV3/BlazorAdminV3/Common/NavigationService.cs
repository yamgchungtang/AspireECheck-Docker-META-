
using NIECheckCommon.Common;
using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using static BlazorAdminV3.Components.Layout.NavMenu;
namespace BlazorAdminV3.Common
{
    public class NavigationService /*: INotifyPropertyChanged*/
    {
       // public ObservableCollection<PanelBarItem> PanelBarItems { get; private set; }
        public List<PanelBarItem> PanelBarItems { get; private set; }
        public List<PanelBarItem> ExpandedItems { get; set; } = new ();

       // public IEnumerable<object> ExpandedItems { get; set; } = new List<object>();

        public NavigationService()
        {
            // Initialize navigation items
            PanelBarItems = new /*ObservableCollection<PanelBarItem>*/List<PanelBarItem>
            {
                new PanelBarItem { Text = "Home",  Url = "/", Disabled = false },
                new PanelBarItem { Text = "Products",  Url = "/products", Disabled = false },
                new PanelBarItem { Text = "Contact", Url = "/contact", Disabled = false }
            };
        }

        public void LoadItems(List<PanelBarItemModel> PanelBarItemsIn)
        {
            PanelBarItems = new /*ObservableCollection<PanelBarItem>();*/List<PanelBarItem>();
            foreach (var item in PanelBarItemsIn)
            {
                var newone = new PanelBarItem();
                ObjectCloner.DuckCopyDeep(newone,item);
                PanelBarItems.Add(newone);
            }
        }

        public void LoadExpandedItems(List<PanelBarItemModel> PanelBarItemsIn)
        {
            var items =  new ObservableCollection<PanelBarItem>();
            ExpandedItems = new();
            foreach (var item in PanelBarItemsIn)
            {
                var newone = new PanelBarItem();
                ObjectCloner.DuckCopyDeep(newone, item);
                ExpandedItems.Add(newone);
            }
            //ExpandedItems = items;
        }


        public List<PanelBarItemModel> ConvertToPanelBarItemModel()
        {
            List<PanelBarItemModel> res = new List<PanelBarItemModel>();
            foreach (var item in PanelBarItems)
            {
                var newone = new PanelBarItemModel();
                ObjectCloner.DuckCopyDeep(newone, item);
                res.Add(newone);
            }
            return res;
        }

        public List<PanelBarItemModel> ConvertToExpandedItems()
        {
            List<PanelBarItemModel> res = new List<PanelBarItemModel>();
            foreach (var item in ExpandedItems)
            {
                var newone = new PanelBarItemModel();
                ObjectCloner.DuckCopyDeep(newone, item);
                res.Add(newone);
            }
            return res;
        }

        public void DisableNextItem()
        {
            var itemToDisable = PanelBarItems.FirstOrDefault(i => !i.Disabled);
            if (itemToDisable != null)
            {
                itemToDisable.Disabled = true;
                OnPropertyChanged(nameof(PanelBarItems));
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;
        private bool _isUpdating = false;
        protected void OnPropertyChanged(string propertyName)
        {
            if (!_isUpdating)
            {
                _isUpdating = true;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
                _isUpdating = false;
            }

            //PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

    public class NavigationItem : INotifyPropertyChanged
    {
        private bool isDisabled;
        public string Name { get; set; }
        public string Description { get; set; }
        public string Url { get; set; }

        public bool IsDisabled
        {
            get => isDisabled;
            set
            {
                isDisabled = value;
                OnPropertyChanged(nameof(IsDisabled));
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

}
