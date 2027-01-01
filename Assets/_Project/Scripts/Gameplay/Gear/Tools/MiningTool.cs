using System;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Creatures;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Player;

namespace Novent.Gameplay.Gear.Tools
{
    /// <summary>
    /// Drill and cutters: hold the trigger on a node and it takes a hit every interval. They differ only
    /// in their rows of MiningToolStats.csv. They never hurt creatures.
    /// </summary>
    public sealed class MiningTool : ITool
    {
        private const int Unlimited = -1;

        private readonly ToolContext _context;
        private MiningLevelDef _stats;
        private string _targetId;
        private int _steps;
        private int _intervalSteps;
        private string _checkedId;
        private Verdict _checkedVerdict;

        public MiningTool(string id, ToolContext context)
        {
            Id = id;
            _context = context ?? throw new ArgumentNullException(nameof(context));
            Refresh();
        }

        public string Id { get; }
        public bool HasBitten { get; private set; }
        public float Range => _stats.Range;
        public float CooldownRatio => _targetId != null && _intervalSteps > 0 ? 1f - _steps / (float)_intervalSteps : 0f;
        public int Ammo => Unlimited;
        public int AmmoCapacity => Unlimited;
        public ToolBeam Beam => _targetId != null ? new ToolBeam(_targetId, 0f, 1f, false) : ToolBeam.None;

        public void Refresh()
        {
            var level = _context.LevelOf(Id);
            _stats = _context.Content.Mining(Id, level) ?? _stats
                ?? throw new InvalidOperationException($"MiningToolStats has no row for {Id} level {level}.");
            _checkedId = null;
        }

        public void Step(in ToolStep step)
        {
            var node = step.IsSelected && step.CanFire && step.Command.FireHeld ? _context.FindNode(_stats.Range) : null;
            if (node == null)
            {
                Release();
                return;
            }
            var verdict = Check(node);
            if (!verdict.IsOk)
            {
                Release();
                if (step.Command.FirePressed)
                {
                    _context.PostNotice(verdict.Reason);
                }
                else
                {
                    _context.KeepNotice(verdict.Reason);
                }
                return;
            }

            if (_targetId != node.Id)
            {
                _targetId = node.Id;
                HasBitten = false;
                _steps = 0;
            }
            _intervalSteps = SimulationSteps.From(_stats.HitInterval, step.DeltaTime);
            _steps++;
            if (_steps >= _intervalSteps)
            {
                _steps = 0;
                HasBitten = true;
                _context.PublishBite(Id, node);
                _context.Requests.Send(new DamageNodeRequest { NodeId = node.Id, Amount = _stats.Damage });
            }
        }

        public void Release()
        {
            _targetId = null;
            HasBitten = false;
            _steps = 0;
        }

        public void HandleHit(in FlyerHit hit)
        {
            if (hit.InterruptsMining)
            {
                Release();
            }
        }

        public Verdict Check(ICreature creature)
        {
            return GearText.NoEffect;
        }

        public Verdict Check(MapNode node)
        {
            // The answer for one node changes only with the tool's level, and building a reason allocates.
            if (_checkedId != node.Id)
            {
                _checkedId = node.Id;
                _checkedVerdict = MiningRules.Check(_context.Content, node.Definition, Id, _context.LevelOf(Id));
            }
            return _checkedVerdict;
        }
    }
}
