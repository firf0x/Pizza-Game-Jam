using System.Collections.Generic;
using Godot;
using Game.Materials;

namespace Game.MeltingPot
{
    public partial class Pot : Area2D
    {
        [Export] private Container spriteContainer;

        [ExportGroup("Fill Visual")]
        [Export] private CanvasItem fillVisual;
        [Export] private string fillPercentParameter = "fill_percent";
        [Export] private bool invertFill = false;

        [ExportGroup("Fill Animation")]
        [Export] private float fillAnimationDuration = 0.3f;
        [Export] private Tween.TransitionType fillAnimationTransition = Tween.TransitionType.Cubic;
        [Export] private Tween.EaseType fillAnimationEase = Tween.EaseType.Out;

        [ExportGroup("Completion Sequence")]
        [Export] private AnimationPlayer completionAnimationPlayer;
        [Export] private string completionAnimationFirst = "start";
        [Export] private string completionAnimationSecond = "complete";
        [Export] private PackedScene rewardPrefab;
        [Export] private Node2D rewardSpawnPoint;
        [Export] private string rewardAnimationName = "appear";

        [ExportGroup("Alloy Textures")]
        [Export] private Texture2D stoneTexture;
        [Export] private Texture2D copperTexture;
        [Export] private Texture2D ironTexture;
        [Export] private Texture2D goldTexture;
        [Export] private Texture2D titaniumTexture;
        [Export] private Texture2D mithrilTexture;

        [ExportGroup("Generation")]
        [Export] private int minSprites = 1;
        [Export] private int maxSprites = 5;

        [ExportGroup("Behavior")]
        [Export] public AlloyPool Pool { get; set; }
        [Export] private bool autoGenerateOnReady = true;
        [Export] private bool regenerateOnComplete = true;

        [ExportGroup("Sprite Appearance")]
        [Export] private Vector2 spriteSize = new(64, 64);
        [Export] private int spriteSpacing = 12;

        [ExportGroup("Consumed Appearance")]
        [Export] private Color consumedTint = new(1f, 1f, 1f, 0.3f);

        [Signal] public delegate void CompletedEventHandler();

        private readonly SlotManager _slotManager = new();
        private readonly FillController _fillController = new();

        private bool _isCompletionSequencePlaying;

        public ObjectRequest CurrentRequest { get; private set; }

        public override void _Ready()
        {
            _slotManager.Initialize(spriteContainer, spriteSize, spriteSpacing, consumedTint);
            _slotManager.Completed += OnSlotManagerCompleted;

            _fillController.Initialize(
                this,
                fillVisual,
                fillPercentParameter,
                invertFill,
                fillAnimationDuration,
                fillAnimationTransition,
                fillAnimationEase);

            BodyEntered += OnBodyEntered;

            if (autoGenerateOnReady)
                GenerateAndDisplay();
        }

        private void OnSlotManagerCompleted()
        {
            if (_isCompletionSequencePlaying) return;

            bool hasFirst = completionAnimationPlayer != null
                && !string.IsNullOrEmpty(completionAnimationFirst)
                && completionAnimationPlayer.HasAnimation(completionAnimationFirst);

            // Если анимация не настроена – ведём себя как раньше.
            if (!hasFirst)
            {
                SpawnReward();
                EmitSignal(SignalName.Completed);
                if (regenerateOnComplete)
                    GenerateAndDisplay();
                return;
            }

            _isCompletionSequencePlaying = true;
            completionAnimationPlayer.AnimationFinished += OnFirstAnimationFinished;
            completionAnimationPlayer.Play(completionAnimationFirst);
        }

        private void OnFirstAnimationFinished(StringName animName)
        {
            if (animName != completionAnimationFirst) return;
            completionAnimationPlayer.AnimationFinished -= OnFirstAnimationFinished;

            bool hasSecond = completionAnimationPlayer.HasAnimation(completionAnimationSecond);
            if (!hasSecond)
            {
                FinishCompletionSequence();
                return;
            }

            completionAnimationPlayer.AnimationFinished += OnSecondAnimationFinished;
            completionAnimationPlayer.Play(completionAnimationSecond);
        }

        private void OnSecondAnimationFinished(StringName animName)
        {
            if (animName != completionAnimationSecond) return;
            completionAnimationPlayer.AnimationFinished -= OnSecondAnimationFinished;
            FinishCompletionSequence();
        }

        private void FinishCompletionSequence()
        {
            SpawnReward();
            EmitSignal(SignalName.Completed);

            if (regenerateOnComplete)
                GenerateAndDisplay();

            _isCompletionSequencePlaying = false;
        }

        private void SpawnReward()
        {
            if (rewardPrefab == null || rewardSpawnPoint == null) return;

            var reward = rewardPrefab.Instantiate<Node2D>();
            GetParent().AddChild(reward);
            reward.GlobalPosition = rewardSpawnPoint.GlobalPosition;

            var rewardAnimPlayer = reward.GetNodeOrNull<AnimationPlayer>("AnimationPlayer");
            if (rewardAnimPlayer != null
                && !string.IsNullOrEmpty(rewardAnimationName)
                && rewardAnimPlayer.HasAnimation(rewardAnimationName))
            {
                rewardAnimPlayer.Play(rewardAnimationName);
            }
        }

        public void GenerateAndDisplay()
        {
            Display(new ObjectRequest(minSprites, maxSprites, allowEmpty: false));
        }

        public void Display(ObjectRequest request)
        {
            _slotManager.Clear();
            CurrentRequest = request;

            if (spriteContainer != null)
            {
                foreach (var alloy in request.Alloys)
                {
                    if (!alloy.HasValue) continue;
                    AddSlotForAlloy(alloy.Value);
                }

                if (_slotManager.TotalRequired == 0)
                {
                    var forced = request.RollAlloy(allowEmpty: false);
                    if (forced.HasValue)
                        AddSlotForAlloy(forced.Value);
                }
            }

            _fillController.UpdateProgress(_slotManager.TotalRequired, _slotManager.Remaining);
        }

        private void AddSlotForAlloy(AlloyEnum alloy)
        {
            var texture = ResolveTexture(alloy);
            _slotManager.AddSlot(alloy, texture);
        }

        private void OnBodyEntered(Node2D body)
        {
            if (body is not Alloy alloy) return;
            if (!alloy.IsActive) return;
            if (alloy.IsQueuedForDeletion()) return;

            if (!_slotManager.TryConsume(alloy)) return;

            if (Pool != null)
                Pool.Despawn(alloy);
            else
                alloy.QueueFree();

            _fillController.UpdateProgress(_slotManager.TotalRequired, _slotManager.Remaining);
            _slotManager.CheckCompletion();
        }

        private Texture2D ResolveTexture(AlloyEnum alloy) => alloy switch
        {
            AlloyEnum.Stone    => stoneTexture,
            AlloyEnum.Copper   => copperTexture,
            AlloyEnum.Iron     => ironTexture,
            AlloyEnum.Gold     => goldTexture,
            AlloyEnum.Titanium => titaniumTexture,
            AlloyEnum.Mithril  => mithrilTexture,
            _                  => null,
        };

        public void SetFillPercent(float percent01)
        {
            _fillController.SetRawPercent(percent01);
        }

        public void SetFillPercentInstant(float percent01)
        {
            _fillController.SetRawPercentInstant(percent01);
        }

        public Dictionary<AlloyEnum, int> GetRemainingAlloyCounts() => _slotManager.GetRemainingCounts();
    }
}