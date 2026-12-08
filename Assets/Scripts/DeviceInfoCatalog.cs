using UnityEngine;

public static class DeviceInfoCatalog
{
    public const string LockTitle = "锁";
    public const string LockDescription =
        "熄灭上方的所有灯以开启锁，下面隐藏着器件或是通关的按钮。\n锁一旦被打开就不会重新锁上。";

    public const string LampTitle = "灯";
    public const string LampDescription = "指示对应颜色接收器的状态。";

    public static string TitleFor(string type)
    {
        switch (type)
        {
            case "emitter":
                return "激光发射器";

            case "receiver":
                return "激光接收器";

            case "cylindrical_lens":
                return "凸透镜";

            case "mirror":
                return "平面镜";

            case "wall":
                return "墙";

            case "concave_mirror":
                return "凹面镜";

            case "prism":
                return "三棱镜";

            case "filter":
                return "滤光片";

            default:
                return "器件";
        }
    }

    public static string DescriptionFor(string type)
    {
        switch (type)
        {
            case "emitter":
                return "发射一道固定颜色的激光。";

            case "receiver":
                return "接受一种或多种颜色的激光并合成，若符合接收器的颜色，则会触发全局事件，熄灭所有对应颜色的灯。";

            case "cylindrical_lens":
            case "mirror":
            case "concave_mirror":
                return "基础的光学器件。";

            case "wall":
                return "阻断光线的固定墙体。";

            case "prism":
                return "基础的光学器件，将复色光分解成固定的红、绿、蓝组分。";

            case "filter":
                return "用于滤过入射光的某一或某些固定组分。";

            default:
                return string.Empty;
        }
    }

    public static string[] ColorsFor(DeviceConfigEntry entry)
    {
        if (entry == null)
        {
            return new string[0];
        }

        switch (entry.type)
        {
            case "emitter":
            case "filter":
                return SingleColor(entry.color);

            case "receiver":
                return SingleColor(entry.color);

            default:
                return new string[0];
        }
    }

    private static string[] SingleColor(string color)
    {
        return string.IsNullOrEmpty(color) ? new string[0] : new[] { color };
    }
}
