using DoWhatta.Platform.DTO.Features.ProductNavigations.Models;
using DoWhatta.Platform.Entities;
using NavigationTypeUi = DoWhatta.Platform.Entities.NavigationType;

namespace DoWhatta.API.Features.ProductNavigations.Assembler
{
    public static class NavMenuAssembler
    {
        public static NavMenu Build(IEnumerable<ProductNavigation> navigations)
        {
            #region Guard

            if (navigations == null || !navigations.Any())
                return new NavMenu();

            #endregion

            #region Lookup

            var lookup = navigations
                .OrderBy(n => n.DisplayOrder)
                .ToLookup(n => n.ParentId);

            #endregion

            #region Build Menu

            var menu = new NavMenu();

            foreach (var category in lookup[null]
                .Where(x => x.NavigationType == NavigationType.Category))
            {
                #region Category Item

                menu.NavMenuList.Add(new NavMenuItem
                {
                    Type = NavigationTypeUi.Category,
                    Name = category.Name,
                    Icon = category.Icon
                });

                #endregion

                #region Menu Items under Category

                foreach (var menuItem in lookup[category.Id]
                    .Where(x => x.NavigationType == NavigationType.Menu))
                {
                    var subMenus = lookup[menuItem.Id]
                        .Where(x => x.NavigationType == NavigationType.Menu)
                        .Select(x => new SubNavMenuItem
                        {
                            Name = x.Name,
                            Path = x.Route
                        })
                        .ToList();

                    menu.NavMenuList.Add(new NavMenuItem
                    {
                        Type = NavigationTypeUi.Menu,
                        Name = menuItem.Name,
                        Icon = menuItem.Icon,
                        Path = menuItem.Route,
                        IsHasChild = subMenus.Any(),
                        SubCategory = subMenus.Any() ? subMenus : null
                    });
                }

                #endregion
            }

            #endregion

            return menu;
        }
    }
}
