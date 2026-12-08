using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Xml.Linq;
using Telerik.Pivot.Core;

namespace BlazorAdminV3.Common
{
    public class ObservableList<T> : ObservableCollection<T> where T : INotifyPropertyChanged
    {
        private readonly Action _stateChangedCallback;

        // Constructor that accepts StateHasChanged as a callback
        public ObservableList(Action stateChangedCallback)
        {
            _stateChangedCallback = stateChangedCallback;
        }

        protected override void InsertItem(int index, T item)
        {
            base.InsertItem(index, item);
            item.PropertyChanged += ItemPropertyChanged;
            _stateChangedCallback?.Invoke(); // Update Blazor UI
        }

        protected override void RemoveItem(int index)
        {
            this[index].PropertyChanged -= ItemPropertyChanged;
            base.RemoveItem(index);
            _stateChangedCallback?.Invoke(); // Update Blazor UI
        }
        private bool _isUpdating = false;
        private void ItemPropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (!_isUpdating)
            {
                _isUpdating = true;
                _stateChangedCallback?.Invoke();
                _isUpdating = false;
            }

            //_stateChangedCallback?.Invoke(); // Update Blazor UI when an item's property changes
        }
    }
	//----------//----------//----------//----------//----------//
    public class PanelBarItem : INotifyPropertyChanged
    {
        private string? id; // Unique identifier (optional)
        public string Id { get => id; set { if (id != value) { id = value; OnPropertyChanged(nameof(Id)); } } }// Display text
		//-----
        private string? parentId;
        public string ParentId { get => parentId; set { if (parentId != value) { parentId = value; OnPropertyChanged(nameof(ParentId)); } } }// Display text
		//----------
        private string? icon { get; set; } // Telerik icon (Blazor)
        public string Icon { get => icon; set { if (icon != value) { icon = value; OnPropertyChanged(nameof(Icon)); } } }// Display text
        private string text;
        public string Text { get=> text; set {if (text != value) { text = value; OnPropertyChanged(nameof(Text)); } } }// Display text
        private string? url;// Navigation URL
        public string Url { get => url; set { if (url != value) { url = value; OnPropertyChanged(nameof(Url)); } } }// Display text
        private string? imageUrl; // URL of an image icon
        public string ImageUrl { get => imageUrl; set { if (imageUrl != value) { imageUrl = value; OnPropertyChanged(nameof(ImageUrl)); } } }// Display text
        private string? content; // Custom HTML content
        public string Content { get => content; set { if (content != value) { content = value; OnPropertyChanged(nameof(Content)); } } }// Display text
		//----------
        private bool disabled ; // Disable the item
        public bool Disabled { get => disabled; set { if (disabled != value) { disabled = value; OnPropertyChanged(nameof(Disabled)); } } }// Display text
        private bool expanded { get; set; } = false; // Expand item by default
        public bool Expanded { get => expanded; set { if (expanded != value) { expanded = value; OnPropertyChanged(nameof(Expanded)); } } }// Display text
        private bool selected ; // Select the item by default
        public bool Selected { get => selected; set { if (selected != value) { selected = value; OnPropertyChanged(nameof(Selected)); } } }// Display text
        private bool hasChildren ; // Select the item by default
        public bool HasChildren { get => hasChildren; set { if (hasChildren != value) { hasChildren = value; OnPropertyChanged(nameof(hasChildren)); } } }// Display text
		//----------
        private string? spriteCssClass; // Custom CSS class for icons
        public string SpriteCssClass { get => spriteCssClass; set { if (spriteCssClass != value) { spriteCssClass = value; OnPropertyChanged(nameof(SpriteCssClass)); } } }// Display text
		//----------
        public List<PanelBarItem> items ; // Child items (sub-items)
        public List<PanelBarItem> Items { get => items; set { if (items != value) { items = value; OnPropertyChanged(nameof(Items)); } } }// Display text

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
        //Constructor to allow easier initialization
        public PanelBarItem(string text, string? url = null, bool expanded = false)
        {
            Text = text;
            Url = url;
            Expanded = expanded;
        }

        public PanelBarItem()
        {
          
        }
    }
}
