using System.Xml.Linq;
using Avalonia.Controls;
using DaocUiForge.Core.Editing;
using static DaocUiForge.Core.Localization.Strings;

namespace DaocUiForge.App;

/// <summary>
/// What the right mouse button offers on the preview and on the element list.
/// DAoCEd's <c>ControlNode.fillPreviewPopup</c> puts the drawing order, the
/// position actions, visibility, the clipboard, delete and the properties
/// there; the HTML original has no context menu at all.
///
/// <para><b>Why the actions are not shared with the property toolbar.</b> They
/// call the same <see cref="ElementEditor"/> methods, but a menu is not a row
/// of buttons: it has separators, submenus and different labels, and the two
/// sets are not the same either — "Add control" belongs on the menu of the
/// empty stage and nowhere near an element's toolbar. The one thing they must
/// share is the clipboard, and that lives on
/// <see cref="PropertyEditor.Clipboard"/> for exactly that reason.</para>
/// </summary>
public static class ElementMenu
{
    /// <summary>What the host has to do once the menu changed something.</summary>
    /// <param name="Redraw">
    /// Draw the window again and put the selection on this node. Null selects
    /// nothing, which is what a delete leaves behind.
    /// </param>
    /// <param name="Rebuild">Rebuild the property panel for this element.</param>
    public sealed record Host(
        Action<XNode?> Redraw,
        Action<XElement?> Rebuild,
        Action AddControl,
        Action AddComment,
        Action Settings,
        Func<string, Task<bool>> ConfirmDelete);

    /// <summary>
    /// Build the menu for what was clicked. <paramref name="def"/> is the
    /// element under the pointer, or null for the empty stage — where the only
    /// sensible offers are the ones that need no element.
    /// </summary>
    public static ContextMenu Build(XElement window, XElement? def, PropertyEditor properties, Host host)
    {
        var menu = new ContextMenu { Placement = PlacementMode.Pointer };
        var items = new List<Control>();

        if (def is not null)
        {
            items.Add(Item(T("Properties"), () => host.Rebuild(def)));
            items.Add(new Separator());

            items.Add(new MenuItem
            {
                Header = T("Drawing order"),
                ItemsSource = new Control[]
                {
                    Item(T("Forward"), () => { if (ElementEditor.MoveForward(def)) host.Redraw(def); }),
                    Item(T("Back"), () => { if (ElementEditor.MoveBackward(def)) host.Redraw(def); }),
                    Item(T("To the front"), () => { if (ElementEditor.MoveToFront(def)) host.Redraw(def); }),
                    Item(T("To the back"), () => { if (ElementEditor.MoveToBack(def)) host.Redraw(def); }),
                },
            });

            items.Add(Item(T("Position 0,0"), () =>
            {
                ElementEditor.ResetPosition(def);
                host.Redraw(def);
            }));

            items.Add(Item(ElementEditor.IsVisible(def) ? T("Hide") : T("Show"), () =>
            {
                ElementEditor.ToggleVisible(def);
                host.Redraw(def);
            }));

            items.Add(new Separator());
            items.Add(Item(T("Cut"), () =>
            {
                properties.Clipboard = ElementEditor.Cut(def);
                host.Redraw(null);
            }));
            items.Add(Item(T("Copy"), () => properties.Clipboard = ElementEditor.Copy(def)));
            items.Add(Item(T("Duplicate"), () => host.Redraw(ElementEditor.Duplicate(def))));
        }

        // Paste is offered with and without an element: behind the one under
        // the pointer, else at the end of the window.
        var paste = Item(T("Paste"), () =>
        {
            if (properties.Clipboard is null) return;
            host.Redraw(ElementEditor.PasteInto(window, def, properties.Clipboard));
        });
        paste.IsEnabled = properties.Clipboard is not null;
        items.Add(paste);

        if (def is not null)
        {
            items.Add(new Separator());
            var delete = Item(T("Delete"), async () =>
            {
                if (!await host.ConfirmDelete(T("Delete this element?"))) return;
                ElementEditor.Delete(def);
                host.Redraw(null);
            });
            items.Add(delete);
        }

        items.Add(new Separator());
        items.Add(Item(T("Add control…"), host.AddControl));
        items.Add(Item(T("Add comment…"), host.AddComment));
        items.Add(new Separator());
        items.Add(Item(T("Settings…"), host.Settings));

        menu.ItemsSource = items;
        return menu;
    }

    private static MenuItem Item(string header, Action run)
    {
        var item = new MenuItem { Header = header };
        item.Click += (_, _) => run();
        return item;
    }

    private static MenuItem Item(string header, Func<Task> run)
    {
        var item = new MenuItem { Header = header };
        item.Click += async (_, _) => await run();
        return item;
    }
}
