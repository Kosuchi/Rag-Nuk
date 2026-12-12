using Godot;

public partial class FighterView : Node3D
{
    public FighterDef Def { get; private set; }

    private Node3D _pivot;
    private Node3D _face;
    private MeshInstance3D _shadow;
    private Tween _idle;
    private Tween _action;
    private AnimationPlayer _anim;
    private double _clipLength;
    private float _facing = 1f;
    private Vector3 _pivotHome;
    private bool _ko;

    public void Setup(FighterDef def, float facing, float? yaw = null)
    {
        Def = def;
        _facing = facing;
        _ko = false;

        _pivot = new Node3D { Name = "Pivot" };
        AddChild(_pivot);

        _face = new Node3D { Name = "Face" };
        _pivot.AddChild(_face);

        var model = LoadNormalized(def.ModelPath);
        _face.AddChild(model);
        _anim = FindAnimation(model);
        // The avatar models look along +X. Left fighter looks right, right fighter
        // looks left, and both turn a little toward the camera. The lineup passes
        // its own yaw so every model faces the camera.
        _face.Rotation = new Vector3(0f, yaw ?? (facing > 0f ? -0.45f : Mathf.Pi + 0.45f), 0f);

        BuildShadow();
        _pivotHome = _pivot.Position;
        StartIdle();
    }

    // Put a loaded model into the idle pose and hold it. The roster portraits use
    // this so the tiles show the idle stance, not the bare T-pose.
    public static void PoseIdle(Node3D model, float seconds)
    {
        var anim = FindAnimation(model);
        var clip = anim == null ? null : Clip(anim, "Idle");
        if (clip == null) return;

        anim.Play(clip);
        anim.Seek(seconds, true);
        anim.Pause();
    }

    public Vector3 ChestWorld()
    {
        return _pivot.GlobalPosition + new Vector3(0f, 1.15f, 0.2f);
    }

    private static AnimationPlayer FindAnimation(Node root)
    {
        if (root is AnimationPlayer player) return player;
        foreach (var child in root.GetChildren())
        {
            var found = FindAnimation(child);
            if (found != null) return found;
        }
        return null;
    }

    private static string Clip(AnimationPlayer anim, string wanted)
    {
        foreach (var name in anim.GetAnimationList())
        {
            if (name == wanted || name.EndsWith("|" + wanted)) return name;
        }
        return null;
    }

    private bool PlayClip(string wanted, bool loop, float speed = 1f)
    {
        var name = _anim == null ? null : Clip(_anim, wanted);
        if (name == null)
        {
            _clipLength = 0;
            return false;
        }

        var clip = _anim.GetAnimation(name);
        if (clip != null) clip.LoopMode = loop ? Animation.LoopModeEnum.Linear : Animation.LoopModeEnum.None;
        _anim.SpeedScale = speed;
        _anim.Play(name, 0.12);
        _clipLength = loop || clip == null ? 0 : clip.Length / speed;
        return true;
    }

    public void StartIdle()
    {
        _idle?.Kill();
        _pivot.Position = _pivotHome;
        _pivot.Rotation = Vector3.Zero;
        if (PlayClip("Idle", true)) return;
        _idle = CreateTween();
        _idle.SetLoops();
        _idle.TweenProperty(_pivot, "position:y", _pivotHome.Y + 0.05f, 1.1f)
            .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        _idle.TweenProperty(_pivot, "position:y", _pivotHome.Y, 1.1f)
            .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
    }

    public void ResetPose()
    {
        _action?.Kill();
        _ko = false;
        _pivot.Position = _pivotHome;
        _pivot.Rotation = Vector3.Zero;
        _pivot.Scale = Vector3.One;
        StartIdle();
    }

    public void Attack(int direction, string clip)
    {
        var played = PlayClip(clip, false, 1.4f);
        Lunge(direction, played ? 0.4f : 0.55f, played ? (float)_clipLength : 0.36f);
    }

    public void Lunge(int direction, float distance = 0.55f, float length = 0.36f)
    {
        if (_ko) return;
        _action?.Kill();
        _idle?.Kill();
        _pivot.Position = _pivotHome;
        _action = CreateTween();
        _action.TweenProperty(_pivot, "position:x", _pivotHome.X + direction * distance, length * 0.35f)
            .SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        _action.TweenProperty(_pivot, "position:x", _pivotHome.X, length * 0.65f)
            .SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.In);
        _action.TweenCallback(Callable.From(StartIdle));
    }

    public void GuardPose()
    {
        if (_ko) return;
        _action?.Kill();
        _idle?.Kill();
        _action = CreateTween();
        _action.TweenProperty(_pivot, "rotation:z", -_facing * 0.24f, 0.16f);
        _action.Parallel().TweenProperty(_pivot, "position:y", _pivotHome.Y - 0.06f, 0.16f);
        _action.TweenInterval(0.45f);
        _action.TweenProperty(_pivot, "rotation:z", 0f, 0.2f);
        _action.Parallel().TweenProperty(_pivot, "position:y", _pivotHome.Y, 0.2f);
        _action.TweenCallback(Callable.From(StartIdle));
    }

    public void DodgePose()
    {
        if (_ko) return;
        _action?.Kill();
        _idle?.Kill();
        _action = CreateTween();
        _action.TweenProperty(_pivot, "position:x", _pivotHome.X - _facing * 0.75f, 0.14f)
            .SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        _action.Parallel().TweenProperty(_pivot, "rotation:z", _facing * 0.12f, 0.14f);
        _action.TweenInterval(0.25f);
        _action.TweenProperty(_pivot, "position:x", _pivotHome.X, 0.18f);
        _action.Parallel().TweenProperty(_pivot, "rotation:z", 0f, 0.18f);
        _action.TweenCallback(Callable.From(StartIdle));
    }

    public void Hit()
    {
        if (_ko) return;
        var played = PlayClip("Hit", false, 1.25f);
        var length = played ? (float)_clipLength : 0.3f;
        _action?.Kill();
        _idle?.Kill();
        _action = CreateTween();
        _action.TweenProperty(_pivot, "position:x", _pivotHome.X - _facing * 0.4f, length * 0.18f);
        _action.Parallel().TweenProperty(_pivot, "rotation:z", _facing * 0.12f, length * 0.18f);
        _action.TweenProperty(_pivot, "position:x", _pivotHome.X, length * 0.82f);
        _action.Parallel().TweenProperty(_pivot, "rotation:z", 0f, length * 0.82f);
        _action.TweenCallback(Callable.From(StartIdle));
    }

    public void Ko()
    {
        _ko = true;
        _idle?.Kill();
        _action?.Kill();
        if (PlayClip("KO", false)) return;
        _action = CreateTween();
        _action.SetParallel();
        _action.TweenProperty(_pivot, "rotation:z", _facing * 1.35f, 0.55f)
            .SetTrans(Tween.TransitionType.Bounce).SetEase(Tween.EaseType.Out);
        _action.TweenProperty(_pivot, "position:y", _pivotHome.Y + 0.15f, 0.55f);
    }

    private void BuildShadow()
    {
        _shadow = new MeshInstance3D
        {
            Name = "Shadow",
            Mesh = new CylinderMesh { TopRadius = 0.72f, BottomRadius = 0.72f, Height = 0.01f, RadialSegments = 24 },
            MaterialOverride = new StandardMaterial3D
            {
                AlbedoColor = new Color(0f, 0f, 0f, 0.42f),
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha
            },
            Position = new Vector3(0f, 0.02f, 0.1f)
        };
        AddChild(_shadow);
    }

    public static Node3D LoadNormalized(string path)
    {
        var scene = GD.Load<PackedScene>(path);
        var holder = new Node3D { Name = "Model" };
        if (scene == null)
        {
            var fallback = new MeshInstance3D { Mesh = new CapsuleMesh { Radius = 0.4f, Height = 1.8f } };
            holder.AddChild(fallback);
            return holder;
        }

        var instance = scene.Instantiate<Node3D>();
        holder.AddChild(instance);

        var box = new Aabb();
        var first = true;
        Accumulate(instance, Transform3D.Identity, ref box, ref first);
        if (first || box.Size.Y <= 0.0001f)
        {
            var fallback = new MeshInstance3D { Mesh = new CapsuleMesh { Radius = 0.4f, Height = 1.8f } };
            holder.AddChild(fallback);
            return holder;
        }

        var scale = 2.0f / box.Size.Y;
        var center = box.GetCenter();
        holder.Scale = Vector3.One * scale;
        holder.Position = new Vector3(-center.X * scale, -box.Position.Y * scale, -center.Z * scale);
        return holder;
    }

    private static void Accumulate(Node node, Transform3D parent, ref Aabb box, ref bool first)
    {
        var transform = parent;
        if (node is Node3D node3D) transform = parent * node3D.Transform;

        if (node is MeshInstance3D meshInstance && meshInstance.Mesh != null)
        {
            var local = TransformAabb(transform, meshInstance.GetAabb());
            box = first ? local : box.Merge(local);
            first = false;
        }

        foreach (var child in node.GetChildren())
        {
            if (child is Node childNode) Accumulate(childNode, transform, ref box, ref first);
        }
    }

    private static Aabb TransformAabb(Transform3D transform, Aabb box)
    {
        var center = transform * box.GetCenter();
        var extent = transform.Basis.X.Abs() * box.Size.X * 0.5f
                   + transform.Basis.Y.Abs() * box.Size.Y * 0.5f
                   + transform.Basis.Z.Abs() * box.Size.Z * 0.5f;
        return new Aabb(center - extent, extent * 2f);
    }
}
