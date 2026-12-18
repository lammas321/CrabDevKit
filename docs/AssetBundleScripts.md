# Custom scripts in Asset Bundles
Needs CrabDevKit 1.5.0 or newer.

Your own MonoBehaviours can be put on objects in an Asset Bundle, and keep the values you gave them in the Unity editor.

In Unity, make a script with just the fields, without an assembly definition:
```cs
namespace MyMod
{
    public class Spinner : MonoBehaviour
    {
        public Transform target;
        public Color[] colors;
        [SerializeField] private float speed = 90f;
    }
}
```
In your mod, make the real one with the same namespace, name and fields:
```cs
[InjectSerializedFields]
public class Spinner(IntPtr pointer) : MonoBehaviour(pointer)
{
    public Transform target;
    public Il2CppStructArray<Color> colors;
    [InjectedSerializeField] private float speed;

    private void Update()
        => target.Rotate(0f, speed * Time.deltaTime, 0f);
}
```
Then register it with `ClassInjector.RegisterTypeInIl2Cpp<Spinner>()` before loading the bundle.
- Arrays and lists have to be Il2Cpp ones, like `Il2CppStructArray` above. Registering throws an exception if a field's type isn't supported.
- Mark public fields that Unity shouldn't save with `[NonSerialized]`.