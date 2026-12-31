using System.Collections.Generic;
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Editor
{
    // One static mesh per approved item. Source FBX import matrix is not
    // assumed to be identity: fit against the independent Blender roundtrip
    // per-slot envelopes. This catches axis, unit and X-reflection mistakes.
    public static class ExpansionItemNativeBaker
    {
        private const string Art = "Assets/_Game/Art/Items/ExpansionItemModels/";
        private const string Resource = "Assets/_Game/Floors/ChildhoodII/Resources/ExpansionItemModels/";
        private const float Fit = .0015f;
        private sealed class Slot
        {
            public readonly string Name;
            public readonly int Triangles;
            public readonly Vector3 Min, Max;
            public readonly float Roughness, Metallic;
            public Slot(string name, int triangles, Vector3 min, Vector3 max, float roughness, float metallic)
            { Name=name;Triangles=triangles;Min=min;Max=max;Roughness=roughness;Metallic=metallic; }
        }
        private sealed class Item
        {
            public readonly string Id;
            public readonly int Triangles;
            public readonly Vector3 Min, Max;
            public readonly Slot[] Slots;
            public Item(string id, int triangles, Vector3 min, Vector3 max, params Slot[] slots)
            { Id = id; Triangles = triangles; Min = min; Max = max; Slots = slots; }
        }

        private static readonly Item[] Approved =
        {
            new Item("uncontrolled_anger", 3076, new Vector3(-0.204017177f, 0.000499977f, -0.186286122f), new Vector3(0.213127196f, 0.569000006f, 0.226999998f),
                new Slot("Fist_KnuckleLeather", 872, new Vector3(-0.183790088f, 0.226685181f, -0.059641514f), new Vector3(0.213127196f, 0.569000006f, 0.197871715f), 0.649999976f, 0.000000000f),
                new Slot("Fist_TerracottaLeather", 1148, new Vector3(-0.183736458f, 0.069254830f, -0.091522887f), new Vector3(0.133290067f, 0.547124684f, 0.196286455f), 0.720000029f, 0.000000000f),
                new Slot("Fist_DarkSeams", 168, new Vector3(-0.167246491f, 0.344570756f, 0.147943869f), new Vector3(0.132261246f, 0.445894629f, 0.195557848f), 0.829999983f, 0.000000000f),
                new Slot("Base_WornEdges", 408, new Vector3(-0.204017177f, 0.017403390f, -0.183691427f), new Vector3(0.206725016f, 0.153392091f, 0.226999998f), 0.680000007f, 0.000000000f),
                new Slot("Base_TarredAsh", 256, new Vector3(-0.201832116f, 0.000499977f, -0.179671794f), new Vector3(0.204167888f, 0.127772823f, 0.224328205f), 0.720000029f, 0.000000000f),
                new Slot("Fist_TarnishedBrass", 224, new Vector3(-0.184468076f, 0.084066980f, -0.186286122f), new Vector3(0.184594989f, 0.173420772f, 0.182773173f), 0.479999989f, 0.500000000f)),
            new Item("inner_demons", 9806, new Vector3(-0.329956889f, 0.009499971f, -0.214588419f), new Vector3(0.314239979f, 0.532999218f, 0.243411571f),
                new Slot("MaskPedestal_OldBrass", 216, new Vector3(-0.228206933f, 0.100300580f, -0.214588419f), new Vector3(0.239850163f, 0.135223940f, 0.243411571f), 0.569999993f, 0.479999989f),
                new Slot("MaskPedestal_EbonizedWood", 432, new Vector3(-0.286595672f, 0.009499971f, -0.212392166f), new Vector3(0.298005760f, 0.133228332f, 0.237987250f), 0.750000000f, 0.000000000f),
                new Slot("Mask_DeepHollows", 1758, new Vector3(-0.293765485f, 0.127741843f, -0.088434242f), new Vector3(0.286512524f, 0.471477568f, 0.112383336f), 0.930000007f, 0.000000000f),
                new Slot("Mask_DriedWine", 2096, new Vector3(-0.302795321f, 0.077000000f, 0.019134531f), new Vector3(-0.156311318f, 0.299553335f, 0.099590525f), 0.860000014f, 0.000000000f),
                new Slot("Mask_WornIvoryEdges", 608, new Vector3(-0.329956889f, 0.172015294f, -0.024391359f), new Vector3(0.250550002f, 0.321604192f, 0.112958275f), 0.779999971f, 0.000000000f),
                new Slot("Mask_PlasterMauve", 2348, new Vector3(-0.116818510f, 0.181484565f, -0.146822378f), new Vector3(0.127500594f, 0.532999218f, 0.025516128f), 0.860000014f, 0.000000000f),
                new Slot("Mask_AshViolet", 2348, new Vector3(0.133516058f, 0.093238160f, -0.005783705f), new Vector3(0.314239979f, 0.337410659f, 0.113974907f), 0.860000014f, 0.000000000f)),
            new Item("screaming_mirror", 4228, new Vector3(-0.305999994f, -0.000000027f, -0.194000006f), new Vector3(0.305999994f, 0.734729350f, 0.149182990f),
                new Slot("Mirror_DarkenedBack", 728, new Vector3(-0.304477602f, 0.099818856f, -0.146759585f), new Vector3(0.305999994f, 0.734729350f, 0.145327628f), 0.779999971f, 0.000000000f),
                new Slot("Mirror_PewterRim", 416, new Vector3(-0.264104486f, 0.154105440f, -0.060648326f), new Vector3(0.262582093f, 0.709326446f, 0.148558885f), 0.419999987f, 0.649999976f),
                new Slot("Mirror_DarkFractures", 242, new Vector3(-0.238156497f, 0.225728959f, -0.034900151f), new Vector3(0.231655717f, 0.663774192f, 0.128241658f), 0.620000005f, 0.000000000f),
                new Slot("Mirror_PatinaBrass", 1716, new Vector3(-0.179491162f, 0.056987967f, -0.172449619f), new Vector3(0.177968770f, 0.725114405f, -0.009417201f), 0.449999988f, 0.579999983f),
                new Slot("Mirror_QuietGlass", 62, new Vector3(-0.245151743f, 0.176781818f, -0.047196385f), new Vector3(0.243629366f, 0.692010999f, 0.141793281f), 0.239999995f, 0.579999983f),
                new Slot("Mirror_WornWalnut", 944, new Vector3(-0.305999994f, -0.000000027f, -0.194000006f), new Vector3(0.304477602f, 0.730902553f, 0.149182990f), 0.689999998f, 0.000000000f),
                new Slot("Mirror_SilverChips", 120, new Vector3(-0.236203164f, 0.350194842f, -0.033007391f), new Vector3(0.232455477f, 0.663663805f, 0.082801566f), 0.360000014f, 0.449999988f)),
            new Item("sound_collapse", 6556, new Vector3(-0.347000003f, -0.000000080f, -0.310241431f), new Vector3(0.347000003f, 0.787092626f, 0.392098784f),
                new Slot("Collapse_DeepThroat", 264, new Vector3(-0.190315261f, 0.105859466f, -0.233304203f), new Vector3(0.183745861f, 0.361217052f, 0.074218147f), 0.850000024f, 0.000000000f),
                new Slot("Collapse_OxidisedBrass", 3456, new Vector3(-0.347000003f, 0.100014701f, -0.310241431f), new Vector3(0.347000003f, 0.787092626f, 0.392098784f), 0.479999989f, 0.680000007f),
                new Slot("Collapse_RubbedEdges", 188, new Vector3(-0.241965875f, 0.003431797f, -0.299981803f), new Vector3(0.235396460f, 0.039711785f, 0.150018156f), 0.649999976f, 0.000000000f),
                new Slot("Collapse_Verdigris", 864, new Vector3(-0.335526377f, 0.146203995f, -0.154566944f), new Vector3(0.334480196f, 0.775045693f, 0.380637705f), 0.560000002f, 0.540000021f),
                new Slot("Collapse_BellInterior", 1296, new Vector3(-0.331535459f, 0.149983570f, -0.257646084f), new Vector3(0.330422968f, 0.771271586f, 0.378924549f), 0.560000002f, 0.519999981f),
                new Slot("Collapse_BlackenedWalnut", 488, new Vector3(-0.237192243f, -0.000000080f, -0.294981837f), new Vector3(0.230622843f, 0.206403017f, 0.145018160f), 0.759999990f, 0.000000000f)),
            new Item("broken_frequency", 5704, new Vector3(-0.344999999f, 0.004999976f, -0.152769148f), new Vector3(0.344999999f, 0.732482016f, 0.204999924f),
                new Slot("Frequency_TarnishedDial", 1256, new Vector3(-0.294000000f, 0.100000054f, -0.056000121f), new Vector3(0.294299573f, 0.441000015f, 0.204999924f), 0.490000010f, 0.550000012f),
                new Slot("Frequency_RubbedBakelite", 824, new Vector3(-0.310000002f, 0.004999976f, -0.110000022f), new Vector3(0.310000002f, 0.398000032f, 0.159999982f), 0.639999986f, 0.000000000f),
                new Slot("Frequency_AntennaSteel", 164, new Vector3(-0.295673519f, 0.418948680f, -0.152769148f), new Vector3(-0.001543106f, 0.732482016f, -0.019029638f), 0.430000007f, 0.680000007f),
                new Slot("Frequency_GrilleRecess", 2436, new Vector3(-0.290309995f, 0.108064741f, -0.087500133f), new Vector3(0.289310008f, 0.441500008f, 0.199799940f), 0.850000024f, 0.000000000f),
                new Slot("Frequency_CopperWire", 48, new Vector3(-0.150368020f, 0.256576806f, -0.127854228f), new Vector3(0.240112230f, 0.693801582f, 0.203898579f), 0.579999983f, 0.500000000f),
                new Slot("Frequency_WalnutVeneer", 428, new Vector3(-0.344999999f, 0.018999977f, -0.140000120f), new Vector3(0.344999999f, 0.439000040f, 0.139999986f), 0.709999979f, 0.000000000f),
                new Slot("Frequency_AmberDialGlass", 288, new Vector3(0.143000007f, 0.183000073f, 0.188999906f), new Vector3(0.266999990f, 0.333000064f, 0.195999950f), 0.280000001f, 0.250000000f),
                new Slot("Frequency_WovenSpeaker", 260, new Vector3(-0.301500022f, 0.120000049f, 0.157999903f), new Vector3(0.079500005f, 0.372000068f, 0.181999967f), 0.879999995f, 0.000000000f)),
            new Item("nervous_system", 8612, new Vector3(-0.310000002f, 0.000999943f, -0.255000025f), new Vector3(0.310000002f, 0.360098541f, 0.254999995f),
                new Slot("Nerves_FadedCreamBraid", 408, new Vector3(-0.257107437f, 0.240416214f, -0.072702028f), new Vector3(0.258974910f, 0.359862566f, 0.055281449f), 0.870000005f, 0.000000000f),
                new Slot("Nerves_BrittleRedInsulation", 408, new Vector3(-0.076256484f, 0.241508201f, -0.209224179f), new Vector3(0.075865895f, 0.360098541f, 0.187278643f), 0.800000012f, 0.000000000f),
                new Slot("Nerves_OldOliveInsulation", 408, new Vector3(-0.194262207f, 0.240649268f, -0.155356184f), new Vector3(0.194221795f, 0.359884977f, 0.138115972f), 0.779999971f, 0.000000000f),
                new Slot("Nerves_CeramicTerminals", 2156, new Vector3(-0.280519128f, 0.158924401f, -0.230330214f), new Vector3(0.281596214f, 0.297352105f, 0.211021706f), 0.779999971f, 0.000000000f),
                new Slot("Nerves_BrassContacts", 1408, new Vector3(-0.267057687f, 0.176471561f, -0.216676041f), new Vector3(0.267057687f, 0.301251471f, 0.196675882f), 0.479999989f, 0.620000005f),
                new Slot("Nerves_SootedCore", 1392, new Vector3(-0.259677678f, 0.181978464f, -0.200836033f), new Vector3(0.259677678f, 0.303378969f, 0.181559965f), 0.879999995f, 0.000000000f),
                new Slot("Nerves_BakeliteBoard", 260, new Vector3(-0.254999995f, 0.138940141f, -0.214000046f), new Vector3(0.254999995f, 0.178908795f, 0.213999957f), 0.699999988f, 0.000000000f),
                new Slot("Nerves_ExposedCopper", 1872, new Vector3(-0.225111440f, 0.209839419f, -0.180322379f), new Vector3(0.224330738f, 0.312247604f, 0.157274604f), 0.529999971f, 0.610000014f),
                new Slot("Nerves_EbonizedOak", 300, new Vector3(-0.310000002f, 0.000999943f, -0.255000025f), new Vector3(0.310000002f, 0.156974837f, 0.254999995f), 0.740000010f, 0.000000000f)),
            new Item("dead_channel", 7320, new Vector3(-0.329999983f, 0.001999993f, -0.247500107f), new Vector3(0.329999983f, 0.709401608f, 0.288999885f),
                new Slot("Channel_DullAluminium", 1496, new Vector3(-0.223000005f, 0.151240945f, -0.149000183f), new Vector3(0.276999950f, 0.709401608f, 0.260731965f), 0.469999999f, 0.660000026f),
                new Slot("Channel_RubbedRubber", 608, new Vector3(-0.250999987f, 0.159697980f, 0.233999878f), new Vector3(0.263999939f, 0.441265672f, 0.257999897f), 0.870000005f, 0.000000000f),
                new Slot("Channel_AgedBakelite", 900, new Vector3(-0.284999967f, 0.003989846f, -0.239000127f), new Vector3(0.291000009f, 0.494494796f, 0.225999936f), 0.759999990f, 0.000000000f),
                new Slot("Channel_CurvedPhosphor", 288, new Vector3(-0.236999989f, 0.173627123f, 0.240999877f), new Vector3(0.142999992f, 0.427336514f, 0.288999885f), 0.379999995f, 0.219999999f),
                new Slot("Channel_SmokedWalnut", 428, new Vector3(-0.329999983f, 0.043787491f, -0.247500107f), new Vector3(0.329999983f, 0.525337994f, 0.199499965f), 0.720000029f, 0.000000000f),
                new Slot("Channel_VentShadow", 3024, new Vector3(-0.288999975f, 0.001999993f, -0.219999969f), new Vector3(0.288999975f, 0.526332855f, 0.247999951f), 0.930000007f, 0.000000000f),
                new Slot("Channel_TarnishedHardware", 192, new Vector3(-0.079999998f, 0.502454340f, -0.061000142f), new Vector3(-0.002000019f, 0.526332855f, 0.016999854f), 0.529999971f, 0.610000014f),
                new Slot("Channel_CharcoalBezel", 384, new Vector3(-0.291000009f, 0.121392801f, 0.184999868f), new Vector3(0.196999952f, 0.479570836f, 0.251999915f), 0.829999983f, 0.000000000f)),
            new Item("pressure_point", 6008, new Vector3(-0.284999967f, -0.000000050f, -0.239999995f), new Vector3(0.284999967f, 0.623090863f, 0.279999971f),
                new Slot("Pressure_OldBrass", 2120, new Vector3(-0.237999991f, 0.134082243f, -0.201614693f), new Vector3(0.237999991f, 0.623090863f, 0.220385298f), 0.469999999f, 0.680000007f),
                new Slot("Pressure_SocketShadow", 1488, new Vector3(-0.232669994f, 0.141679242f, -0.187201008f), new Vector3(0.232669994f, 0.574749053f, 0.207200900f), 0.910000026f, 0.000000000f),
                new Slot("Pressure_OiledRosewood", 556, new Vector3(-0.222595721f, 0.386814266f, -0.178363234f), new Vector3(-0.008924529f, 0.611410737f, 0.029778302f), 0.589999974f, 0.000000000f),
                new Slot("Pressure_WornSteel", 636, new Vector3(-0.208000004f, 0.132095829f, -0.180000037f), new Vector3(0.208000004f, 0.455784500f, 0.199999958f), 0.389999986f, 0.750000000f),
                new Slot("Pressure_BlackLeather", 288, new Vector3(-0.194671094f, 0.424501657f, -0.154829711f), new Vector3(-0.035033092f, 0.559104621f, 0.005903131f), 0.850000024f, 0.000000000f),
                new Slot("Pressure_FadedCrimsonFelt", 320, new Vector3(-0.099810161f, 0.162885129f, -0.090236068f), new Vector3(0.102189846f, 0.190694809f, 0.111763932f), 0.910000026f, 0.000000000f),
                new Slot("Pressure_WornWalnut", 300, new Vector3(-0.284999967f, -0.000000050f, -0.239999995f), new Vector3(0.284999967f, 0.139048353f, 0.279999971f), 0.720000029f, 0.000000000f),
                new Slot("Pressure_RubbedOakEdge", 300, new Vector3(-0.274999976f, 0.002979548f, -0.230000004f), new Vector3(0.274999976f, 0.044694163f, 0.269999981f), 0.680000007f, 0.000000000f)),
            new Item("damaged_eardrum", 7632, new Vector3(-0.245515049f, -0.000000040f, -0.168499991f), new Vector3(0.250999987f, 0.633762956f, 0.167027205f),
                new Slot("Eardrum_OxidisedBrass", 1532, new Vector3(-0.234235242f, 0.060015511f, -0.088888742f), new Vector3(0.236253306f, 0.614742696f, 0.167027205f), 0.490000010f, 0.620000005f),
                new Slot("Eardrum_DeepResonatorCavity", 520, new Vector3(-0.229774535f, 0.121060655f, -0.096034944f), new Vector3(0.231792599f, 0.606631041f, 0.154356942f), 0.949999988f, 0.000000000f),
                new Slot("Eardrum_FrayedIvoryThread", 1728, new Vector3(-0.103228644f, 0.230985850f, 0.029616402f), new Vector3(0.110554039f, 0.464037836f, 0.140247062f), 0.899999976f, 0.000000000f),
                new Slot("Eardrum_WeatheredRoseBakelite", 1008, new Vector3(-0.245515049f, 0.068319581f, -0.112089097f), new Vector3(0.250999987f, 0.633762956f, 0.161514774f), 0.709999979f, 0.000000000f),
                new Slot("Eardrum_DarkWoodStand", 300, new Vector3(-0.241314054f, -0.000000040f, -0.168499991f), new Vector3(0.243332118f, 0.070000023f, 0.142499983f), 0.750000000f, 0.000000000f),
                new Slot("Eardrum_DarkFiberCreases", 240, new Vector3(-0.183346331f, 0.152493149f, -0.006337227f), new Vector3(0.185275018f, 0.585483909f, 0.158116624f), 0.899999976f, 0.000000000f),
                new Slot("Eardrum_StretchedRoseSilk", 2304, new Vector3(-0.195177302f, 0.141158834f, -0.017666431f), new Vector3(0.197307616f, 0.595218420f, 0.161208808f), 0.839999974f, 0.000000000f)),
            new Item("aftershock", 4308, new Vector3(-0.330000013f, -0.000000042f, -0.235000029f), new Vector3(0.330000013f, 0.570516586f, 0.234999985f),
                new Slot("Echo_DarkCastIron", 744, new Vector3(-0.287499994f, 0.157112971f, -0.173356876f), new Vector3(0.287499994f, 0.570516586f, 0.198988378f), 0.649999976f, 0.449999988f),
                new Slot("Echo_BurnishedBrass", 1676, new Vector3(-0.277999997f, 0.055480611f, -0.185287729f), new Vector3(0.277999997f, 0.556769192f, 0.234284133f), 0.439999998f, 0.649999976f),
                new Slot("Echo_BlackenedFittings", 344, new Vector3(-0.291000009f, 0.077944294f, -0.174788505f), new Vector3(0.291000009f, 0.222620696f, 0.234999985f), 0.819999993f, 0.000000000f),
                new Slot("Echo_PencilRuling", 336, new Vector3(-0.263999999f, 0.204506055f, -0.007317710f), new Vector3(0.263999999f, 0.205951765f, 0.166675359f), 0.899999976f, 0.000000000f),
                new Slot("Echo_AgedGraphPaper", 188, new Vector3(-0.268000007f, 0.190499559f, -0.012786066f), new Vector3(0.268000007f, 0.204246983f, 0.171149448f), 0.920000017f, 0.000000000f),
                new Slot("Echo_OxideTrace", 720, new Vector3(-0.251844376f, 0.205925211f, 0.028457047f), new Vector3(0.250410110f, 0.212388262f, 0.136192843f), 0.899999976f, 0.000000000f),
                new Slot("Echo_WornWalnut", 300, new Vector3(-0.330000013f, -0.000000042f, -0.235000029f), new Vector3(0.330000013f, 0.163004816f, 0.228318647f), 0.759999990f, 0.000000000f)),
            new Item("dead_pixels", 7048, new Vector3(-0.310000002f, -0.000000039f, -0.221500024f), new Vector3(0.310000002f, 0.400405616f, 0.193499982f),
                new Slot("Pixels_BrokenDisplay", 204, new Vector3(-0.271310002f, 0.200624689f, -0.130914852f), new Vector3(0.271310002f, 0.365498304f, 0.152080640f), 0.540000021f, 0.119999997f),
                new Slot("Pixels_TarnishedCyanGlass", 816, new Vector3(-0.159249991f, 0.222967505f, -0.102673210f), new Vector3(0.252499998f, 0.400405616f, 0.133487344f), 0.360000014f, 0.100000001f),
                new Slot("Pixels_FadedMagentaGlass", 408, new Vector3(-0.199749991f, 0.222967505f, -0.102673210f), new Vector3(0.240249991f, 0.370090097f, 0.133487344f), 0.389999986f, 0.100000001f),
                new Slot("Pixels_PalePhosphor", 276, new Vector3(-0.212500006f, 0.242106229f, -0.034711167f), new Vector3(0.159249991f, 0.322282553f, 0.137298852f), 0.479999989f, 0.079999998f),
                new Slot("Pixels_RubbedSteel", 2292, new Vector3(-0.284000009f, 0.174574912f, -0.157725811f), new Vector3(0.284000009f, 0.376074642f, 0.171630040f), 0.479999989f, 0.649999976f),
                new Slot("Pixels_CharcoalDeadCells", 2376, new Vector3(-0.240249991f, 0.221660510f, -0.103409328f), new Vector3(0.240249991f, 0.356639117f, 0.131279022f), 0.720000029f, 0.000000000f),
                new Slot("Pixels_SlateBakelite", 488, new Vector3(-0.310000002f, -0.000000039f, -0.221500024f), new Vector3(0.310000002f, 0.361529291f, 0.193499982f), 0.750000000f, 0.000000000f),
                new Slot("Pixels_BakeliteCircuit", 188, new Vector3(-0.165000007f, 0.175188407f, 0.142487496f), new Vector3(0.165000007f, 0.197482586f, 0.168967932f), 0.850000024f, 0.000000000f)),
            new Item("memory_loss", 2546, new Vector3(-0.255325019f, -0.000000041f, -0.185650036f), new Vector3(0.255325019f, 0.564273059f, 0.167071670f),
                new Slot("Memory_RedEmulsionScratch", 84, new Vector3(-0.170195878f, 0.225082949f, 0.036825251f), new Vector3(0.157215849f, 0.464581370f, 0.133032620f), 0.819999993f, 0.000000000f),
                new Slot("Memory_DarkBacking", 76, new Vector3(-0.027980823f, 0.054872930f, -0.174793571f), new Vector3(0.027980823f, 0.315075308f, -0.007208676f), 0.860000014f, 0.000000000f),
                new Slot("Memory_IvoryMount", 236, new Vector3(-0.205858931f, 0.156331122f, -0.002722357f), new Vector3(0.205858931f, 0.526018202f, 0.145546302f), 0.879999995f, 0.000000000f),
                new Slot("Memory_AgedWalnut", 1240, new Vector3(-0.255325019f, -0.000000041f, -0.185650036f), new Vector3(0.255325019f, 0.564273059f, 0.167071670f), 0.720000029f, 0.000000000f),
                new Slot("Memory_TarnishedFrameInlay", 908, new Vector3(-0.227344215f, 0.136567920f, -0.019107740f), new Vector3(0.227344215f, 0.543471277f, 0.163712427f), 0.479999989f, 0.649999976f),
                new Slot("Memory_FadedFamilyPhoto", 2, new Vector3(-0.183374330f, 0.215211853f, 0.031918529f), new Vector3(0.183374330f, 0.474043280f, 0.129580811f), 0.839999974f, 0.000000000f)),
        };

        // Unity's imported hierarchy carries its unit/axis conversion.
        // Perform handedness correction only if every independent authored
        // material check agrees, and reject any ambiguous orientation.
        public static void Bake() => BakeItems(Approved);

        public static void BakeNext() => BakeItems(Approved.Where(i => i.Id is "sound_collapse" or "broken_frequency" or "nervous_system").ToArray());

        public static void BakeThird() => BakeItems(Approved.Where(i => i.Id is "dead_channel" or "pressure_point" or "damaged_eardrum").ToArray());

        public static void BakeFourth() => BakeItems(Approved.Where(i => i.Id is "aftershock" or "dead_pixels" or "memory_loss").ToArray());

        private static void BakeItems(Item[] items)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) throw new InvalidOperationException("URP Lit is required.");
            Directory.CreateDirectory(Resource);
            AssetDatabase.Refresh();
            foreach (var item in items)
            {
                string dir = Art + item.Id + "/";
                string path = dir + item.Id + "_Static.fbx";
                var importer = AssetImporter.GetAtPath(path) as ModelImporter;
                if (!importer) throw new InvalidOperationException("Missing source " + path);
                bool wasReadable = importer.isReadable;
                bool authoredFineParts = item.Id is "aftershock" or "dead_pixels" or "memory_loss";
                if (!wasReadable || (authoredFineParts && importer.weldVertices))
                {
                    importer.isReadable = true;
                    // Keep the triangle-exact transport's thin engraved detail and distinct UV seams.
                    if(authoredFineParts)importer.weldVertices=false;
                    importer.SaveAndReimport();
                }
                try
                {
                    var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    var filter = model.GetComponentsInChildren<MeshFilter>(true).Single();
                    var original = filter.sharedMesh;
                    if (original.subMeshCount != item.Slots.Length || original.uv.Length != original.vertexCount ||
                        original.normals.Length != original.vertexCount)
                        throw new InvalidOperationException("Unexpected source submeshes or vertex channels " + path);

                    Matrix4x4 unity = filter.transform.localToWorldMatrix;
                    Matrix4x4 flipped = Matrix4x4.Scale(new Vector3(-1, 1, 1)) * unity;
                    var fit = new[] { unity, flipped }.Select(m => (matrix:m, slots:MatchSlots(original,m,item))).Where(x=>x.slots!=null).ToArray();
                    if (fit.Length != 1)
                    {
                        Debug.LogError($"FP_EXPANSION_FIT {item.Id} candidates={fit.Length}");
                        foreach (var m in new[]{unity,flipped})
                        {
                            var vv=original.vertices;
                            for(int s=0;s<original.subMeshCount;s++)
                            {
                                int[] ii=original.GetTriangles(s,true);
                                Vector3 lo=Vector3.one*float.PositiveInfinity,hi=Vector3.one*float.NegativeInfinity;
                                foreach(int i in ii){var pt=m.MultiplyPoint3x4(vv[i]);lo=Vector3.Min(lo,pt);hi=Vector3.Max(hi,pt);}
                                Debug.Log($"FP_EXPANSION_FIT_SLOT {m.determinant:R} slot={s} tris={ii.Length/3} min={lo.ToString("F7")} max={hi.ToString("F7")}");
                            }
                        }
                        foreach(var s in item.Slots)Debug.Log($"FP_EXPANSION_EXPECT {s.Name} tris={s.Triangles} min={s.Min.ToString("F7")} max={s.Max.ToString("F7")}");
                        throw new InvalidOperationException("Cannot uniquely fit source handedness " + path);
                    }
                    var matrix = fit[0].matrix;
                    var slots = fit[0].slots;
                    var mesh = Object.Instantiate(original);
                    mesh.name = item.Id + "_Native";
                    var v = mesh.vertices; var n = mesh.normals; var t = mesh.tangents;
                    var inverseTranspose = matrix.inverse.transpose;
                    for (int i=0;i<v.Length;i++) v[i] = matrix.MultiplyPoint3x4(v[i]);
                    for (int i=0;i<n.Length;i++) n[i] = inverseTranspose.MultiplyVector(n[i]).normalized;
                    for (int i=0;i<t.Length;i++)
                    {
                        Vector3 d = matrix.MultiplyVector(new Vector3(t[i].x,t[i].y,t[i].z)).normalized;
                        t[i] = new Vector4(d.x,d.y,d.z,t[i].w*Mathf.Sign(matrix.determinant));
                    }
                    if (matrix.determinant < 0)
                    {
                        for (int s=0;s<mesh.subMeshCount;s++)
                        {
                            var indices = mesh.GetTriangles(s,true);
                            for(int i=0;i<indices.Length;i+=3) (indices[i+1],indices[i+2])=(indices[i+2],indices[i+1]);
                            mesh.SetTriangles(indices,s,false);
                        }
                    }
                    mesh.vertices=v; mesh.normals=n;
                    if(t.Length==v.Length) mesh.tangents=t; else mesh.RecalculateTangents();
                    MergeAuthoredUv(mesh,item.Id);
                    mesh.RecalculateBounds();
                    if (!Fits(mesh.bounds.min, item.Min) || !Fits(mesh.bounds.max, item.Max) ||
                        mesh.triangles.Length != item.Triangles*3)
                        throw new InvalidOperationException("Native bounds/triangle mismatch " + path);
                    var materials = new Material[slots.Length];
                    for(int i=0;i<slots.Length;i++) materials[i]=BakeMaterial(dir,slots[i],shader);
                    string nativePath=dir+item.Id+"_Native.asset";
                    var saved=AssetDatabase.LoadAssetAtPath<Mesh>(nativePath);
                    if (saved==null) { AssetDatabase.CreateAsset(mesh,nativePath); saved=mesh; }
                    else { EditorUtility.CopySerialized(mesh,saved); Object.DestroyImmediate(mesh); EditorUtility.SetDirty(saved); }

                    var go = new GameObject(item.Id);
                    try
                    {
                        go.AddComponent<MeshFilter>().sharedMesh=saved;
                        var r=go.AddComponent<MeshRenderer>();r.sharedMaterials=materials;
                        // Preserve original pickup policy; in particular the mirror
                        // attack prop must not introduce dynamic shadows or bodies.
                        r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
                        if (!PrefabUtility.SaveAsPrefabAsset(go,Resource+item.Id+".prefab"))
                            throw new InvalidOperationException("Could not save " + item.Id);
                    }
                    finally { Object.DestroyImmediate(go); }
                    Debug.Log($"FP_EXPANSION_ITEM_NATIVE {item.Id} {saved.bounds} tris={item.Triangles} materials={string.Join(",",materials.Select(m=>m.name))} handedness={matrix.determinant}");
                }
                finally
                {
                    if(!wasReadable)
                    {
                        importer=(ModelImporter)AssetImporter.GetAtPath(path);
                        importer.isReadable=false;importer.SaveAndReimport();
                    }
                }
            }
            AssetDatabase.SaveAssets();
        }

        // Earlier Blender files used localized UVКарта and UVMap on different
        // constituent meshes. FBX preserved both channels, but URP samples UV0.
        // Each source corner belongs to exactly one authored coordinate channel.
        // Restore the missing primary coordinates without changing geometry,
        // winding, material indices, transforms, or any of the authored textures.
        private static bool MergeAuthoredUv(Mesh mesh, string id, bool requireRepair = false)
        {
            Vector2[] primary=mesh.uv, secondary=mesh.uv2;
            if(primary.Length!=mesh.vertexCount)throw new InvalidOperationException(id+": UV0 missing");
            int before=CollapsedUvTriangles(mesh,primary);
            if(secondary.Length==0)
            {
                if(requireRepair || before>0)throw new InvalidOperationException(id+": missing secondary UV");
                return false;
            }
            if(secondary.Length!=primary.Length)throw new InvalidOperationException(id+": UV channel length mismatch");
            // A few hand-authored fracture facets have collapsed UVs in both
            // original channels. Preserve those source corners rather than
            // inventing a mapping; recover every corner that has authored UVs.
            int sourceCollapsed=0;
            foreach(int s in Enumerable.Range(0,mesh.subMeshCount))
            {
                var idx=mesh.GetTriangles(s,true);
                for(int i=0;i<idx.Length;i+=3)
                {
                    int a=idx[i],b=idx[i+1],c=idx[i+2];
                    if((primary[a]-primary[b]).sqrMagnitude<1e-14f && (primary[a]-primary[c]).sqrMagnitude<1e-14f &&
                       (secondary[a]-secondary[b]).sqrMagnitude<1e-14f && (secondary[a]-secondary[c]).sqrMagnitude<1e-14f)
                        sourceCollapsed++;
                }
            }
            int recovered=0, conflicted=0;
            for(int i=0;i<primary.Length;i++)
            {
                if(primary[i].sqrMagnitude<1e-14f && secondary[i].sqrMagnitude>=1e-14f)
                { primary[i]=secondary[i]; recovered++; }
                else if(primary[i].sqrMagnitude>=1e-14f && secondary[i].sqrMagnitude>=1e-14f &&
                    (primary[i]-secondary[i]).sqrMagnitude>1e-12f) conflicted++;
            }
            int after=CollapsedUvTriangles(mesh,primary);
            if(conflicted!=0 || after!=sourceCollapsed || (requireRepair && (before==0 || recovered==0)))
                throw new InvalidOperationException($"{id}: ambiguous UV recovery before={before} after={after} vertices={recovered} conflicts={conflicted} sourceCollapsed={sourceCollapsed}");
            if(recovered>0)
            {
                mesh.uv=primary;
                mesh.RecalculateTangents();
                Debug.Log($"FP_EXPANSION_UV {id} recovered={recovered} collapsed={before}->{after} sourceCollapsed={sourceCollapsed} vertices={mesh.vertexCount}");
            }
            return recovered>0;
        }

        private static int CollapsedUvTriangles(Mesh mesh, Vector2[] uv)
        {
            int count=0;
            for(int s=0;s<mesh.subMeshCount;s++)
            {
                var indices=mesh.GetTriangles(s,true);
                for(int i=0;i<indices.Length;i+=3)
                {
                    Vector2 a=uv[indices[i]],b=uv[indices[i+1]],c=uv[indices[i+2]];
                    if((a-b).sqrMagnitude<1e-14f && (a-c).sqrMagnitude<1e-14f)count++;
                }
            }
            return count;
        }

        public static void RepairEarlierUv()
        {
            string[] ids={"uncontrolled_anger","inner_demons","screaming_mirror","sound_collapse","broken_frequency","nervous_system","dead_channel","pressure_point","damaged_eardrum"};
            var planned=new List<(Mesh original,Mesh fixedMesh)>();
            try
            {
                foreach(string id in ids)
                {
                    var original=AssetDatabase.LoadAssetAtPath<Mesh>(Art+id+"/"+id+"_Native.asset");
                    if(!original)throw new InvalidOperationException(id+": native asset missing");
                    var repaired=Object.Instantiate(original);
                    planned.Add((original,repaired));
                    repaired.name=original.name;
                    MergeAuthoredUv(repaired,id,true);
                    if(!original.vertices.SequenceEqual(repaired.vertices)||!original.normals.SequenceEqual(repaired.normals)||
                        !original.triangles.SequenceEqual(repaired.triangles)||original.subMeshCount!=repaired.subMeshCount||
                        original.bounds!=repaired.bounds)throw new InvalidOperationException(id+": geometry changed");
                    for(int i=0;i<original.subMeshCount;i++)
                        if(!original.GetTriangles(i,true).SequenceEqual(repaired.GetTriangles(i,true)))throw new InvalidOperationException(id+": submesh changed");
                }
                // Validate the entire batch before updating a single shared asset/GUID.
                foreach(var entry in planned)
                {
                    EditorUtility.CopySerialized(entry.fixedMesh,entry.original);
                    EditorUtility.SetDirty(entry.original);
                }
                AssetDatabase.SaveAssets();
            }
            finally { foreach(var entry in planned)Object.DestroyImmediate(entry.fixedMesh); }
        }

        private static bool Fits(Vector3 a,Vector3 b) => Vector3.Distance(a,b)<Fit;
        private static Slot[] MatchSlots(Mesh mesh, Matrix4x4 matrix, Item item)
        {
            // The final three triangle-transport models have sub-micrometre roundtrip
            // error. The seismograph trace differs by only 1.4 mm between reflections,
            // so its per-material bounds must be assessed more precisely.
            float tolerance=item.Id is "aftershock" or "dead_pixels" or "memory_loss" ? .0001f : Fit;
            var mapped=new Slot[mesh.subMeshCount]; var vertices=mesh.vertices;
            for(int s=0;s<mesh.subMeshCount;s++)
            {
                if(mesh.GetTopology(s)!=MeshTopology.Triangles)return null;
                int[] ix=mesh.GetTriangles(s,true);
                Vector3 lo=Vector3.one*float.PositiveInfinity, hi=Vector3.one*float.NegativeInfinity;
                foreach(int i in ix){var p=matrix.MultiplyPoint3x4(vertices[i]);lo=Vector3.Min(lo,p);hi=Vector3.Max(hi,p);}
                var matches=item.Slots.Where(q=>q.Triangles*3==ix.Length&&Vector3.Distance(lo,q.Min)<tolerance&&Vector3.Distance(hi,q.Max)<tolerance).ToArray();
                if(matches.Length!=1 || mapped.Contains(matches[0]))return null;
                mapped[s]=matches[0];
            }
            return mapped;
        }

        private static Material BakeMaterial(string dir, Slot slot, Shader shader)
        {
            string texPath=dir+slot.Name+"_BaseColor.png";
            var imp=AssetImporter.GetAtPath(texPath) as TextureImporter;
            if(!imp)throw new InvalidOperationException("Missing texture "+texPath);
            if(!imp.sRGBTexture || imp.textureType!=TextureImporterType.Default || imp.maxTextureSize != 1024)
            {
                imp.sRGBTexture=true;imp.textureType=TextureImporterType.Default;imp.maxTextureSize=1024;imp.SaveAndReimport();
            }
            var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if(!tex)throw new InvalidOperationException("Invalid texture "+texPath);
            string matPath=dir+slot.Name+".mat";
            var mat=AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if(!mat){mat=new Material(shader){name=slot.Name};AssetDatabase.CreateAsset(mat,matPath);}
            else mat.shader=shader;
            mat.SetColor("_BaseColor",Color.white);
            mat.SetTexture("_BaseMap",tex);
            // Preserve the approved faint phosphor trace in a dark gameplay room.
            // Only the screen material emits; the dynamic pickup is not a GI contributor.
            if (slot.Name == "Channel_CurvedPhosphor")
            {
                mat.SetTexture("_EmissionMap",tex);
                mat.SetColor("_EmissionColor",new Color(.72f,.72f,.72f,1f));
                mat.EnableKeyword("_EMISSION");
                mat.globalIlluminationFlags=MaterialGlobalIlluminationFlags.BakedEmissive;
            }
            mat.SetFloat("_Metallic",slot.Metallic);
            mat.SetFloat("_Smoothness",1f-slot.Roughness);
            mat.SetFloat("_Surface",0f);mat.SetFloat("_AlphaClip",0f);
            mat.DisableKeyword("_ALPHATEST_ON");mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetFloat("_ReceiveShadows",0f);mat.EnableKeyword("_RECEIVE_SHADOWS_OFF");
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}