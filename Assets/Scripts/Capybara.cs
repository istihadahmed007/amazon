using UnityEngine;
using UnityEngine.Rendering;

namespace AmazonSurvival
{
    // A family shares a bank, an alarm response and a limited foraging territory.
    public sealed class Capybara : MonoBehaviour
    {
        public enum Behaviour { Graze, Wander, Alert, Escape, Swim }
        public Behaviour State { get; private set; }
        internal Transform head, trunk;
        internal readonly Transform[] legs = new Transform[4];
        internal Capybara[] family;
        internal Vector3 home;
        internal float size;
        internal int bank;
        internal WildlifeHealth health;
        WildlifeClock clock;
        Vector3 destination, danger;
        float decision, alert, alarm, phase, speed, dip, nextSense;

        internal static Vector3 Bank(float z, int side, float offset)
        {
            float x = AmazonTerrainHeight.GetRiverCenterX(z) + side*(AmazonTerrainHeight.GetRiverHalfWidth(z)+offset);
            return new Vector3(x,AmazonTerrainHeight.GetHeight(x,z),z);
        }

        void Sense(PlayerSurvival player)
        {
            float range = player.Sneaking ? 4 : player.NormalizedSpeed > .7f ? 17 : 9;
            var threat = player.transform.position;
            bool scared = (threat-transform.position).sqrMagnitude < range*range;
            if (!scared)
            {
                foreach (var animal in WildlifeHealth.All)
                {
                    if (!animal || !animal.IsAlive || (animal.transform.position-transform.position).sqrMagnitude > 100) continue;
                    if (!animal.TryGetComponent<JunglePredator>(out _) && !animal.TryGetComponent<AmazonCrocodile>(out _)) continue;
                    threat = animal.transform.position;
                    scared = true;
                    break;
                }
            }
            if (!scared) return;
            foreach (var member in family)
            {
                if (!member || !member.health.IsAlive) continue;
                member.danger = threat;
                if (member.alarm <= 0) member.alert = .32f;
                member.alarm = 3.5f;
            }
        }

        void Update()
        {
            if (!health.IsAlive || !GameLoop.Instance || GameLoop.Instance.State != RunState.Playing ||
                !clock.Tick(transform,out float dt)) return;
            Vector3 pos = transform.position;
            alarm -= dt;
            decision -= dt;
            nextSense -= dt;
            if (nextSense <= 0)
            {
                nextSense = Random.Range(.18f,.34f);
                Sense(PlayerSurvival.Instance);
            }

            if (alarm > 0)
            {
                alert -= dt;
                State = alert > 0 ? Behaviour.Alert : Behaviour.Escape;
                float sign = pos.z >= danger.z ? 1 : -1;
                float z = Mathf.Clamp(pos.z + sign*7,home.z-18,home.z+18);
                destination = Bank(z,bank,-3);
            }
            else if (decision <= 0 || State == Behaviour.Escape || State == Behaviour.Alert)
            {
                decision = Random.Range(3f,7f);
                float z = home.z+Random.Range(-7f,7f);
                bool wet = Random.value < .18f && !AmazonTerrainHeight.IsOnLogBridge(AmazonTerrainHeight.GetRiverCenterX(z),z);
                destination = Bank(z,bank,wet ? -2 : Random.Range(2f,6f));
                State = wet ? Behaviour.Swim : Behaviour.Wander;
            }
            Vector3 delta = destination-pos;
            delta.y = 0;
            if (delta.sqrMagnitude < .36f && alarm <= 0) State = Behaviour.Graze;
            float target = State switch
            {
                Behaviour.Escape => 4.6f,
                Behaviour.Wander => .85f,
                Behaviour.Swim => 1.3f,
                _ => 0
            };
            if (delta.sqrMagnitude < .16f) target = 0;
            speed = Mathf.MoveTowards(speed,target,dt*6);
            Vector3 direction = delta.normalized;
            foreach (var member in family)
            {
                if (member == this || !member.health.IsAlive) continue;
                Vector3 away = pos-member.transform.position;
                away.y = 0;
                if (away.sqrMagnitude < 1.44f) direction += away.normalized*(1.2f-away.magnitude);
            }
            if (speed > .01f && direction.sqrMagnitude > .001f)
            {
                transform.rotation = Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(direction),dt*230);
                pos += transform.forward*(dt*speed);
            }
            float floor = AmazonTerrainHeight.GetHeight(pos.x,pos.z);
            float swimLine = AmazonTerrainHeight.WaterLevel-.46f*size;
            bool swimming = floor < swimLine;
            pos.y = Mathf.Max(floor,swimLine);
            transform.position = pos;
            phase += dt*speed*5.7f/size;
            float gait = Mathf.Clamp01(speed);
            dip = Mathf.MoveTowards(dip,State == Behaviour.Graze && !swimming ? 1 : 0,dt*2);
            float pitch = swimming ? 0 : Mathf.Asin(Mathf.Clamp(Vector3.Dot(
                AmazonTerrainHeight.GetNormal(pos.x,pos.z),transform.forward),-.45f,.45f))*Mathf.Rad2Deg;
            trunk.localRotation = Quaternion.Euler(pitch+dip*15,0,Mathf.Sin(phase)*gait*2);
            trunk.localPosition = Vector3.up*(.46f + Mathf.Sin(Time.time*2.6f)*.006f + Mathf.Abs(Mathf.Sin(phase))*.025f*gait);
            head.localRotation = Quaternion.Euler(dip*(36+Mathf.Sin(Time.time*5)*4)-(swimming ? 12 : 0),
                Mathf.Sin(Time.time*1.8f)*(State == Behaviour.Alert ? 24 : 5),0);
            for (int i=0;i<4;i++)
                legs[i].localRotation = Quaternion.Euler(Mathf.Sin(phase)*gait*(i==0 || i==3 ? 29 : -29),0,0);
        }
    }

    internal sealed partial class RainforestModels
    {
        public Capybara[] PopulateBanks(Transform parent)
        {
            var animals = new Capybara[6];
            for (int group=0;group<2;group++)
            {
                var family = new Capybara[3];
                for (int i=0;i<3;i++)
                {
                    float z = (group==0 ? -12 : 56)+i*2;
                    int side = group==0 ? -1 : 1;
                    var root = new GameObject($"Capybara {group+1}.{i+1}");
                    root.transform.SetParent(parent,false);
                    root.transform.position = Capybara.Bank(z,side,3+i);
                    float size = i==2 ? .74f : 1-i*.09f;
                    root.transform.localScale = Vector3.one*size;
                    var animal = root.AddComponent<Capybara>();
                    animals[group*3+i] = family[i] = animal;
                    animal.home = root.transform.position;
                    animal.size = size;
                    animal.bank = side;
                    animal.family = family;
                    animal.health = root.AddComponent<WildlifeHealth>();
                    animal.health.creatureName = "Capybara";
                    animal.health.maxHealth = animal.health.currentHealth = 38;
                    var body = Mount(root.transform,Shape("Capybara barrel",() =>
                    {
                        Loft(Canvas,Vector3.zero,Forward,16,(-.58f,0,0,0),(-.49f,0,.19f,.2f),
                            (-.29f,.015f,.26f,.27f),(.02f,0,.24f,.245f),(.31f,.015f,.19f,.21f),(.46f,.085f,0,0));
                        Oval(Denim,0,-.108f,0,.205f,.15f,.375f);
                    }));
                    animal.trunk = body.transform;
                    animal.trunk.localPosition = Vector3.up*.46f;
                    var head = Mount(body.transform,Shape("Capybara muzzle",() =>
                    {
                        Loft(Canvas,Vector3.zero,Forward,14,(-.12f,0,0,0),(0,.036f,.152f,.166f),
                            (.14f,.034f,.147f,.161f),(.29f,-.013f,.117f,.104f),(.348f,-.023f,.086f,.075f),(.36f,-.03f,0,0));
                        Oval(Dark,0,.008f,.341f,.084f,.045f,.024f);
                        for (int s=-1;s<=1;s+=2)
                        {
                            Oval(Bark,s*.119f,.173f,.014f,.05f,.065f,.027f);
                            Oval(Dark,s*.119f,.174f,.037f,.033f,.044f,.012f);
                            Oval(Iris,s*.126f,.103f,.162f,.026f,.023f,.026f);
                            Oval(Cream,s*.142f,.114f,.173f,.006f,.006f,.006f);
                            Oval(Dark,s*.049f,.024f,.36f,.012f,.009f,.007f);
                        }
                    }));
                    animal.head = head.transform;
                    animal.head.localPosition = new Vector3(0,.105f,.318f);
                    for (int leg=0;leg<4;leg++)
                    {
                        var limb = Mount(root.transform,Shape("Capybara paw",() =>
                        {
                            Loft(Canvas,Vector3.zero,Up,9,(-.35f,0,.04f,.05f),(-.22f,0,.047f,.053f),
                                (-.115f,0,.083f,.095f),(0,0,.098f,.11f),(.08f,0,0,0));
                            Oval(Dark,0,-.35f,.034f,.052f,.03f,.091f,0,7);
                        }));
                        animal.legs[leg] = limb.transform;
                        limb.transform.localPosition = new Vector3(leg%2==0 ? -.135f : .135f,.38f,leg<2 ? .25f : -.32f);
                    }
                    var lod = root.AddComponent<LODGroup>();
                    lod.SetLODs(new[] { new LOD(.022f,root.GetComponentsInChildren<Renderer>()) });
                    lod.RecalculateBounds();
                }
            }
            return animals;
        }
    }
}
