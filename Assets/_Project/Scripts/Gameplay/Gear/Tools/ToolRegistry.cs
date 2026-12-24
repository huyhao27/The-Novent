using System;
using System.Collections.Generic;
using Novent.Gameplay.Shared.Common;

namespace Novent.Gameplay.Gear.Tools
{
    /// <summary>
    /// Makes the tool for an id. A tool with rules of its own is added here; anything with a row in
    /// MiningToolStats.csv is a mining tool and needs no code.
    /// </summary>
    public sealed class ToolRegistry
    {
        private readonly Dictionary<string, Func<ToolContext, ITool>> _factories = new();

        public ToolRegistry()
        {
            Add(GameIds.PlasmaTether, context => new PlasmaTether(context));
            Add(GameIds.StasisGun, context => new StasisGun(context));
            Add(GameIds.PlasmaRifle, context => new PlasmaRifle(context));
        }

        public void Add(string toolId, Func<ToolContext, ITool> factory)
        {
            _factories.Add(toolId, factory);
        }

        /// <summary>Null when no rule and no table row know this id, so the slot stays unusable instead of breaking the trip.</summary>
        public ITool Create(string toolId, ToolContext context)
        {
            if (_factories.TryGetValue(toolId, out var factory))
            {
                return factory(context);
            }
            return context.Content.Mining(toolId, context.LevelOf(toolId)) != null ? new MiningTool(toolId, context) : null;
        }
    }
}
