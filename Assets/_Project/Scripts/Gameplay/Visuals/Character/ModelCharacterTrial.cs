using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.Visuals
{
    /// <summary>Drives the four bodies of the trial scene (U-301) in Play Mode.</summary>
    public sealed class ModelCharacterTrial : MonoBehaviour
    {
        [Tooltip("Behind a wall, in front of a wall, circling with a tool, walking in the station suit.")]
        [SerializeField] private ModelCharacter _hidden;
        [SerializeField] private ModelCharacter _front;
        [SerializeField] private ModelCharacter _flyer;
        [SerializeField] private ModelCharacter _walker;
        [SerializeField] private string _toolId = "TOL-603";

        private void Start()
        {
            Stand(_hidden, new Vector2(-2f, 2f));
            _hidden.SetSeenThrough(true);
            Stand(_front, new Vector2(2f, -2f));
            _flyer.SetHeldTool(_toolId, 1);
            _walker.SetSuit(CharacterSuit.Station);
            _walker.SetPose(CharacterPose.Walk);
        }

        private void Update()
        {
            // Circling while aiming one way: the legs follow the way, the chest the aim.
            var angle = Time.time;
            _flyer.SetPosition(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) - new Vector2(1.5f, 1.5f));
            _flyer.SetPose(CharacterPose.Fly);
            _flyer.SetFacing(new Vector2(-1f, -1f));
            _flyer.SetAim(new Vector2(-1f, -1f), Mathf.Repeat(Time.time, 6f) > 3f);

            // 1.4 u/s over a double step of about 1.4 u.
            _walker.SetStride(Time.time);
            _walker.SetPosition(new Vector2(1.5f, 1.5f));
            _walker.SetFacing(new Vector2(-1f, 0f));
        }

        private static void Stand(ModelCharacter body, Vector2 at)
        {
            body.SetPosition(at);
            body.SetFacing(new Vector2(-1f, -1f));
        }
    }
}
