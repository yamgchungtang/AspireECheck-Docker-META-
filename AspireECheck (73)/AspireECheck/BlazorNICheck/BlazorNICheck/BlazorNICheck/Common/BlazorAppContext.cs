namespace BlazorNICheck.Common
{
    public class BlazorAppContext
    {
        public string? CurrentUserIP { get; set; }
        public int? CurrentUserPort { get; set; }
        public string? Token { get; set; }
        public string? UserName { get; set; }  //drwrAcctNo
        public string? UserID { get; set; }//     userData.IP
        public string? UName { get; set; } //userData.payeeBkCod
        public string? UserBranchID { get; set; } //.PayingBkCod
        public string? UserGroup { get; set; }
        public string? LastLogin { get; set; }


        public string? drwrAcctNo { get; set; } = "EK0214800";
        public string? payingBkCod { get; set; } = "01017000";
        public string? payLoadJson { get; set; }

        public string[]? UserGroupArray { get; set; }
        public string[]? UserClaimArray { get; set; }

        public List<PanelBarItemModel> PanelBarItems { get; set; }
        public IEnumerable<object> ExpandedItems { get; set; } = new List<object>();


    }

    public class PanelBarItemModel //20250305_博士
    {
        public string? Id { get; set; } // Unique identifier (optional)
        //-----
        public string? ParentId { get; set; } // Unique identifier (optional)
        //----------
        public string? Icon { get; set; } // Telerik icon (Blazor)
        public string Text { get; set; } = string.Empty; // Display text
        public string? Url { get; set; } // Navigation URL
        public string? ImageUrl { get; set; } // URL of an image icon
        public string? Content { get; set; } // Custom HTML content
        //----------
        public bool Disabled { get; set; } = false; // Disable the item
        public bool Expanded { get; set; } = false; // Expand item by default
        public bool Selected { get; set; } = false; // Select the item by default
        public bool HasChildren { get; set; } = false; // 20250305_David
        //----------
        public string? SpriteCssClass { get; set; } // Custom CSS class for icons
        //----------
        public List<PanelBarItemModel> Items { get; set; } // Child items (sub-items)

        public string Href { get; set; }
    }
}
