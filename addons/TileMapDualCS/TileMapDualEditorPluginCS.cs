using System;
using System.Threading.Tasks;
using Godot;

namespace TileMapDual;

[Tool]
[GlobalClass]
public partial class TileMapDualEditorPluginCS : EditorPlugin
{
	public Texture2D TileMapDualIcon { get; private set; }

	public Texture2D CursorDualIcon { get; private set; }

	/*
	 * # TODO: create a message queue that groups warnings, errors, and messages into categories
	 * # so that we don't get 300 lines of the same warnings pushed to console every time we undo/redo
	 */
	public override void _EnterTree()
	{
		//Register Custom Nodes
		TileMapDualIcon = GD.Load<Texture2D>("res://addons/TileMapDualCS/tile_map_dual.svg");
		CursorDualIcon = GD.Load<Texture2D>("res://addons/TileMapDualCS/cursor_dual.svg");
		var tileMapDual=GD.Load<Script>("res://addons/TileMapDualCS/TileMapDual.cs");
		var cursorDual=GD.Load<Script>("res://addons/TileMapDualCS/CursorDual.cs");

		AddCustomType("TileMapDual","TileMapLayer",tileMapDual,TileMapDualIcon);
		AddCustomType("CursorDual","Sprite2D",tileMapDual,CursorDualIcon);
		TileMapDual.Autotile = Autotile;
		TileMapDual.Popup = PopupProxy;
	}

	private async void PopupProxy(string arg1, string arg2)
	{
		try
		{
			await Popup(arg1, arg2);
		}
		catch (Exception e)
		{
			throw; // TODO handle exception
		}
	}

	async Task Popup(string title, string message)
	{
		var popup = new AcceptDialog();
		EditorInterface.Singleton.GetBaseControl().AddChild(popup);
		popup.Name = "TileMapDualPopup";
		popup.Title = title;
		popup.DialogText = message;
		popup.PopupCentered();
		await ToSignal(popup, AcceptDialog.SignalName.Confirmed);
		popup.QueueFree();
	}
	public void Autotile(int sourceId, TileSetAtlasSource atlas, TileSet tileSet)
	{

		// Get UndoRedo manager (editor only)
		var urm = GetUndoRedo();

		urm.CreateAction(
			"Create tiles in non-transparent texture regions",
			UndoRedo.MergeMode.All,
			this,
			true
		);

		// NOTE: Atlas is assumed auto-generated with no extra peering info
		TerrainPreset.Singleton.WriteDefaultPreset(urm, tileSet, atlas);

		urm.CommitAction();
	}
}
