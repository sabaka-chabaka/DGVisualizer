using DGVisualizer.UI.ViewModels;
using Xunit;

namespace DGVisualizer.Tests;

public class ActivityBarTests
{
    [Fact]
    public void ActivityBar_DefaultItems_AreRegistered()
    {
        var vm = new MainViewModel();

        Assert.Equal(3, vm.ActivityBarItems.Count);
        Assert.Equal(2, vm.TopActivityBarItems.Count);
        Assert.Single(vm.BottomActivityBarItems);

        Assert.Contains(vm.TopActivityBarItems, item => item.Id == "project-tree");
        Assert.Contains(vm.TopActivityBarItems, item => item.Id == "filters");
        Assert.Contains(vm.BottomActivityBarItems, item => item.Id == "settings");
    }

    [Fact]
    public void ActivityBar_ModularRegistration_CanRegisterCustomItem()
    {
        var vm = new MainViewModel();
        var initialCount = vm.ActivityBarItems.Count;

        var customItem = new ActivityBarItemViewModel("recent-solutions", "Recent Solutions", "🕒", content: "Recent content");
        vm.RegisterActivityBarItem(customItem);

        Assert.Equal(initialCount + 1, vm.ActivityBarItems.Count);
        Assert.Contains(customItem, vm.TopActivityBarItems);
        Assert.False(customItem.IsActive);

        // Duplicate ID should not be added again
        vm.RegisterActivityBarItem(new ActivityBarItemViewModel("recent-solutions", "Duplicate", "🕒"));
        Assert.Equal(initialCount + 1, vm.ActivityBarItems.Count);
    }

    [Fact]
    public void ActivityBar_ToggleItem_OpensAndClosesDrawer()
    {
        var vm = new MainViewModel();
        var item1 = vm.ActivityBarItems[0];
        var item2 = vm.ActivityBarItems[1];

        Assert.False(vm.IsSidePanelOpen);
        Assert.Null(vm.ActiveItem);
        Assert.False(item1.IsActive);

        // Click item1 -> opens side panel drawer and activates item1
        vm.ToggleActivityBarItem(item1);
        Assert.True(vm.IsSidePanelOpen);
        Assert.Same(item1, vm.ActiveItem);
        Assert.True(item1.IsActive);
        Assert.False(item2.IsActive);

        // Click item2 -> switches active item, drawer remains open
        vm.ToggleActivityBarItem(item2);
        Assert.True(vm.IsSidePanelOpen);
        Assert.Same(item2, vm.ActiveItem);
        Assert.False(item1.IsActive);
        Assert.True(item2.IsActive);

        // Click item2 again -> collapses side panel drawer
        vm.ToggleActivityBarItem(item2);
        Assert.False(vm.IsSidePanelOpen);
        Assert.Null(vm.ActiveItem);
        Assert.False(item2.IsActive);
    }

    [Fact]
    public void ActivityBar_ItemToggleCommand_WorksViaSetToggleAction()
    {
        var vm = new MainViewModel();
        var item = vm.ActivityBarItems[0];

        item.ToggleCommand.Execute(null);
        Assert.True(vm.IsSidePanelOpen);
        Assert.Same(item, vm.ActiveItem);

        item.ToggleCommand.Execute(null);
        Assert.False(vm.IsSidePanelOpen);
        Assert.Null(vm.ActiveItem);
    }
}
