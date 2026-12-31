using System;
using System.Collections.Generic;
using System.IO;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace Mod
{
    public class Regeneration : MonoBehaviour
    {
        public PersonBehaviour Person;
        private void Start() => StartCoroutine(RegenCoroutine());
        private IEnumerator RegenCoroutine()
        {
            if (Person.IsAlive())
            {
                foreach (LimbBehaviour Limb in Person.Limbs)
                    if (Limb.gameObject.activeSelf && Limb.NodeBehaviour.IsConnectedToRoot)
                    {
                        Limb.HealLimb();
                    }
            }
            yield return new WaitForSeconds(0.01f);
            StartCoroutine(RegenCoroutine());
        }
    }
    class DoorBehaviour : MonoBehaviour
    {
        private void Start()
        {
            renderer = gameObject.GetComponent<SpriteRenderer>();
            UpdateState();
        }
        void UpdateState()
        {
            if (Activated)
            {
                renderer.sprite = B;
            }
            else
            {
                renderer.sprite = A;
            }
        }
        private void Use()
        {
            if (!base.enabled)
            {
                return;
            }

            SetActivated(!Activated);
        }
        private void SetActivated(bool activated)
        {
            Activated = activated;
            UpdateState();
        }

        public bool Activated = false;
        [SkipSerialisation]
        public SpriteRenderer renderer;
        [SkipSerialisation]
        public Sprite A;
        [SkipSerialisation]
        public Sprite B;
    }
    internal class Dont : MonoBehaviour
    {
        private void OnDisable()
        {
            gameObject.BetterDestroy<Dont>();
            gameObject.GetOrAddComponent<Dont>();
        }
    }
    public static class Utility
    {
        internal static void BetterDestroy<T>(this GameObject Instance) where T : Component
        {
            foreach (Component component in Instance.GetComponents<T>())
                MonoBehaviour.Destroy(component);
        }
        internal static void OnlyOneTimeAction(this GameObject gameObject, UnityAction Action)
        {
            if (!gameObject.GetComponent<Dont>()) Action.Invoke();
            gameObject.GetOrAddComponent<Dont>();
        }
        internal static void HealLimb(this LimbBehaviour limb)
        {
            limb.PhysicalBehaviour.BurnProgress -= limb.PhysicalBehaviour.BurnProgress * 0.01f;
            limb.SkinMaterialHandler.AcidProgress -= limb.SkinMaterialHandler.AcidProgress * 0.01f;
            if (!limb.IsZombie) limb.SkinMaterialHandler.RottenProgress -= limb.SkinMaterialHandler.RottenProgress * 0.01f;
            for (int i = 0; i < limb.SkinMaterialHandler.damagePoints.Length; i++)
                limb.SkinMaterialHandler.damagePoints[i].z *= 1.15f;
            limb.SkinMaterialHandler.Sync();
            limb.HealBone();
            limb.Numbness = 0;
            
            limb.LungsPunctured = false;
            limb.CirculationBehaviour.HealBleeding();
            limb.CirculationBehaviour.IsPump = limb.CirculationBehaviour.WasInitiallyPumping;
            limb.CirculationBehaviour.AddLiquid(limb.GetOriginalBloodType(), (limb.CirculationBehaviour.Limits.y - limb.CirculationBehaviour.GetAmountOfBlood()) * 2f);
            limb.CirculationBehaviour.BloodFlow = 1;
            limb.Health = Mathf.Clamp(limb.Health += limb.InitialHealth * 1.15f * 1.15f, limb.InitialHealth * 1.15f, limb.InitialHealth * 1.15f);
            limb.InternalTemperature = limb.BodyTemperature;
        }
    }
    class ColliderDebug : MonoBehaviour
    {
        void Updete()
        {
            foreach (Collider2D coller in gameObject.GetComponents<Collider2D>())
            {
                ModAPI.Draw.Collider(coller); 
            }
        }
    }
    
    public class Mod
    {
        public static void Main()
        {
            CategoryBuilder.Create("1922 The Great Offensive", "Turks And Greeks", ModAPI.LoadSprite("flags.png"));

            ModAPI.Register(
                new Modification()
                {
                    OriginalItem = ModAPI.FindSpawnable("Stick"),
                    NameOverride = "Flag of 'Grand National Assembly of Turkey'",
                    NameToOrderByOverride = "!",
                    DescriptionOverride = "How happy is the one who says I am a Turk!",
                    CategoryOverride = ModAPI.FindCategory("1922 The Great Offensive"),
                    ThumbnailOverride = ModAPI.LoadSprite("empire flag.png"),
                    AfterSpawn = (Instance) =>
                    {
                        Instance.GetComponent<SpriteRenderer>().sprite = ModAPI.LoadSprite("empire flag prop coll.png", 1f); 
                        AudioSource AS = Instance.AddComponent<AudioSource>();
                        AS.loop = false;
                        AS.clip = ModAPI.LoadSound("hood.mp3");
                        foreach (var c in Instance.GetComponents<Collider2D>())
                        {
                            GameObject.Destroy(c);
                        }
                        if (Instance.GetComponent<DoorBehaviour>() == null)
                        {
                            Instance.AddComponent(typeof(DoorBehaviour));
                        }
                        var Door = Instance.GetComponent<DoorBehaviour>();
                        Door.A = ModAPI.LoadSprite("empire flag prop.png");
                        Door.B = ModAPI.LoadSprite("empire flag prop off.png");
                        Instance.AddComponent<UseEventTrigger>().Action = () =>
                        {
                            AS.Play();
                            Instance.GetComponent<PhysicalBehaviour>().RefreshOutline();
                        };
                        Instance.GetComponent<PhysicalBehaviour>().Properties = ModAPI.FindPhysicalProperties("Wood");
                        Instance.FixColliders();
                    }
                }
            );

            ModAPI.Register(
                new Modification()
                {
                    OriginalItem = ModAPI.FindSpawnable("Human"),
                    NameOverride = "Turkish General",
                    DescriptionOverride = "", 
                    CategoryOverride = ModAPI.FindCategory("1922 The Great Offensive"), 
                    ThumbnailOverride = ModAPI.LoadSprite("imp comm ic.png"), 
                    AfterSpawn = (Instance) => 
                    {
                        var skin = ModAPI.LoadTexture("imp comm.png");
                        Instance.GetComponent<PersonBehaviour>().SetBodyTextures(skin);
                        var person = Instance.GetComponent<PersonBehaviour>();
                    }
                }
            );

            ModAPI.Register(
                new Modification()
                {
                    OriginalItem = ModAPI.FindSpawnable("Human"),
                    NameOverride = "Turkish Soldier", 
                    DescriptionOverride = "Brainwashed machine for killing. Not even human anymore.",
                    CategoryOverride = ModAPI.FindCategory("1922 The Great Offensive"), 
                    ThumbnailOverride = ModAPI.LoadSprite("Soldier 504 ic.png"), 
                    AfterSpawn = (Instance) => 
                    {
                        var skin = ModAPI.LoadTexture("Soldier 504.png");
                        Instance.GetComponent<PersonBehaviour>().SetBodyTextures(skin);
                        var person = Instance.GetComponent<PersonBehaviour>();
                        GameObject Limb4 = person.Limbs[4].gameObject;
                        Limb4.GetComponent<SpriteRenderer>().sprite = ModAPI.LoadSprite("soldier 504 leg.png");
                        Limb4.GetComponent<SpriteRenderer>().material.SetTexture("_FleshTex", ModAPI.LoadSprite("str leg f.png").texture);
                        Limb4.GetComponent<SpriteRenderer>().material.SetTexture("_BoneTex", ModAPI.LoadSprite("str leg b.png").texture);
                        GameObject Limb7 = person.Limbs[7].gameObject;
                        Limb7.GetComponent<SpriteRenderer>().sprite = ModAPI.LoadSprite("soldier 504 leg2.png");
                        Limb7.GetComponent<SpriteRenderer>().material.SetTexture("_FleshTex", ModAPI.LoadSprite("str leg f.png").texture);
                        Limb7.GetComponent<SpriteRenderer>().material.SetTexture("_BoneTex", ModAPI.LoadSprite("str leg b.png").texture);
                    }
                }
            );

            ModAPI.Register(
                new Modification()
                {
                    OriginalItem = ModAPI.FindSpawnable("Rod"),
                    NameOverride = "Turkish General cap",
                    NameToOrderByOverride = "!",
                    DescriptionOverride = "",
                    CategoryOverride = ModAPI.FindCategory("1922 The Great Offensive"),
                    ThumbnailOverride = ModAPI.LoadSprite("imp comm cap ic.png"),
                    AfterSpawn = (Instance) =>
                    {
                        Instance.GetComponent<SpriteRenderer>().sprite = ModAPI.LoadSprite("imp comm cap.png", 1f);
                        ArmorBehaviour armor = Instance.AddComponent<ArmorBehaviour>();
                        armor.stabResistance = 15f;
                        armor.armorPiece = "Head";
                        armor.armorTier = 1;
                        Instance.GetComponent<PhysicalBehaviour>().Properties = ModAPI.FindPhysicalProperties("Wood");
                        Instance.GetComponent<PhysicalBehaviour>().InitialMass = 0.01f;
                        Instance.GetComponent<PhysicalBehaviour>().TrueInitialMass = 0.01f;
                        Instance.FixColliders();
                    }
                }
            );

            ModAPI.Register(
                new Modification()
                {
                    OriginalItem = ModAPI.FindSpawnable("Rod"),
                    NameOverride = "Turkish Officer cap",
                    NameToOrderByOverride = "!",
                    DescriptionOverride = "",
                    CategoryOverride = ModAPI.FindCategory("1922 The Great Offensive"),
                    ThumbnailOverride = ModAPI.LoadSprite("soldier 504 cap ic.png"),
                    AfterSpawn = (Instance) =>
                    {
                        Instance.GetComponent<SpriteRenderer>().sprite = ModAPI.LoadSprite("soldier 504 cap.png", 1f); 
                        ArmorBehaviour armor = Instance.AddComponent<ArmorBehaviour>();
                        armor.stabResistance = 15f;
                        armor.armorPiece = "Head";
                        armor.armorTier = 1;
                        Instance.GetComponent<PhysicalBehaviour>().Properties = ModAPI.FindPhysicalProperties("Wood");
                        Instance.GetComponent<PhysicalBehaviour>().InitialMass = 0.01f;
                        Instance.GetComponent<PhysicalBehaviour>().TrueInitialMass = 0.01f;
                        Instance.FixColliders();
                    }
                }
            );

            ModAPI.Register(
                new Modification()
                {
                    OriginalItem = ModAPI.FindSpawnable("Rifle"), 
                    NameOverride = "Hotchkiss M1922", 
                    DescriptionOverride = "",
                    CategoryOverride = ModAPI.FindCategory("1922 The Great Offensive"), 
                    ThumbnailOverride = ModAPI.LoadSprite("rose gun ic.png"), 
                    AfterSpawn = (Instance) => 
                    {
                        Instance.GetComponent<SpriteRenderer>().sprite = ModAPI.LoadSprite("rose gun.png");
                        var firearm = Instance.GetComponent<FirearmBehaviour>();
                        firearm.Automatic = true;
                        firearm.AutomaticFireInterval = 0.19f;
                        Cartridge customCartridge = ModAPI.FindCartridge("50 BMG"); 
                        customCartridge.name = "50 BMG"; 
                        customCartridge.Damage *= 0.5f; 
                        customCartridge.StartSpeed *= 0.8f; 
                        customCartridge.PenetrationRandomAngleMultiplier *= 0.7f; 
                        customCartridge.Recoil *= 1f; 
                        customCartridge.ImpactForce *= 1f; 
                        firearm.Cartridge = customCartridge;
                        firearm.ShotSounds = new AudioClip[]
                        {
                            ModAPI.LoadSound("heavyshoot.mp3"),
                        };
                        Instance.FixColliders();
                    }
                }
            );

            ModAPI.Register(
                new Modification()
                {
                    OriginalItem = ModAPI.FindSpawnable("Rifle"), 
                    NameOverride = "Mauser 87", 
                    DescriptionOverride = "",
                    CategoryOverride = ModAPI.FindCategory("1922 The Great Offensive"), 
                    ThumbnailOverride = ModAPI.LoadSprite("rose rifle ic.png"), 
                    AfterSpawn = (Instance) =>
                    {
                        Instance.GetComponent<SpriteRenderer>().sprite = ModAPI.LoadSprite("rose rifle.png");
                        var firearm = Instance.GetComponent<FirearmBehaviour>();
                        firearm.ShotSounds = new AudioClip[]
                        {
                            ModAPI.LoadSound("hfl ahh shot.mp3"),
                        };
                        Instance.FixColliders();
                    }
                }
            );

            ModAPI.Register(
                new Modification()
                {
                    OriginalItem = ModAPI.FindSpawnable("Revolver"), 
                    NameOverride = "Webley Revolver",
                    DescriptionOverride = "",
                    CategoryOverride = ModAPI.FindCategory("1922 The Great Offensive"), 
                    ThumbnailOverride = ModAPI.LoadSprite("rose revolver ic.png"), 
                    AfterSpawn = (Instance) =>
                    {
                        Instance.GetComponent<SpriteRenderer>().sprite = ModAPI.LoadSprite("rose revolver.png");
                        var firearm = Instance.GetComponent<FirearmBehaviour>();
                        firearm.ShotSounds = new AudioClip[]
                        {
                            ModAPI.LoadSound("da fast shot.mp3"),
                        };
                        Instance.FixColliders();
                    }
                }
            );

            ModAPI.Register(
                new Modification()
                {
                    OriginalItem = ModAPI.FindSpawnable("Human"), 
                    NameOverride = "Mustapha Kemal Pasha - Grand National Assembly of Turkey ", 
                    DescriptionOverride = "The homeland within the national boundaries is an indivisible whole, it cannot be divided.",
                    CategoryOverride = ModAPI.FindCategory("1922 The Great Offensive"),
                    ThumbnailOverride = ModAPI.LoadSprite("imper ic.png"), 
                    AfterSpawn = (Instance) => 
                    {
                        var skin = ModAPI.LoadTexture("imper.png");
                        Instance.GetComponent<PersonBehaviour>().SetBodyTextures(skin);
                        var person = Instance.GetComponent<PersonBehaviour>();
                        
                        GameObject Limb = person.Limbs[0].gameObject;
                        Limb.GetComponent<SpriteRenderer>().sprite = ModAPI.LoadSprite("imper h.png");
                        Limb.GetComponent<SpriteRenderer>().material.SetTexture("_FleshTex", ModAPI.LoadSprite("headgore.png").texture);
                        Limb.GetComponent<SpriteRenderer>().material.SetTexture("_BoneTex", ModAPI.LoadSprite("grl skull.png").texture);
                        AudioSource AS = Instance.AddComponent<AudioSource>();
                        AS.loop = false;
                        AS.clip = ModAPI.LoadSound("hair.mp3");

                        if (Limb.GetComponent<DoorBehaviour>() == null)
                        {
                            Limb.AddComponent(typeof(DoorBehaviour));
                        }
                        var Door = Limb.GetComponent<DoorBehaviour>();
                        Door.A = ModAPI.LoadSprite("imper h.png");
                        Door.B = ModAPI.LoadSprite("imper h off.png");
                        Limb.AddComponent<UseEventTrigger>().Action = () =>
                        {
                            AS.Play();
                            Limb.GetComponent<PhysicalBehaviour>().RefreshOutline();
                        };
                    }
                }
            );

            ModAPI.Register(
                new Modification()
                {
                    OriginalItem = ModAPI.FindSpawnable("Stick"),
                    NameOverride = "Bag",
                    NameToOrderByOverride = "!",
                    DescriptionOverride = "",
                    CategoryOverride = ModAPI.FindCategory("1922 The Great Offensive"),
                    ThumbnailOverride = ModAPI.LoadSprite("imp bag ic.png"),
                    AfterSpawn = (Instance) =>
                    {
                        Instance.GetComponent<SpriteRenderer>().sprite = ModAPI.LoadSprite("imp bag.png", 1f); 
                        ArmorBehaviour armor = Instance.AddComponent<ArmorBehaviour>();
                        armor.stabResistance = 15f;
                        armor.armorPiece = "UpperBody";
                        armor.armorTier = 1;
                        Instance.GetComponent<PhysicalBehaviour>().InitialMass = 0.01f;
                        Instance.GetComponent<PhysicalBehaviour>().TrueInitialMass = 0.01f;
                        Instance.FixColliders();
                    }
                }
            );

            ModAPI.Register(
                new Modification()
                {
                    OriginalItem = ModAPI.FindSpawnable("Stick"),
                    NameOverride = "Bags",
                    NameToOrderByOverride = "!",
                    DescriptionOverride = "",
                    CategoryOverride = ModAPI.FindCategory("1922 The Great Offensive"),
                    ThumbnailOverride = ModAPI.LoadSprite("imp bag2 ic.png"),
                    AfterSpawn = (Instance) =>
                    {
                        Instance.GetComponent<SpriteRenderer>().sprite = ModAPI.LoadSprite("imp bag2.png", 1f); 
                        ArmorBehaviour armor = Instance.AddComponent<ArmorBehaviour>();
                        armor.stabResistance = 15f;
                        armor.armorPiece = "LowerBody";
                        armor.armorTier = 1;
                        Instance.GetComponent<PhysicalBehaviour>().InitialMass = 0.01f;
                        Instance.GetComponent<PhysicalBehaviour>().TrueInitialMass = 0.01f;
                        Instance.FixColliders();
                    }
                }
            );

            ModAPI.Register(
                new Modification()
                {
                    OriginalItem = ModAPI.FindSpawnable("Stick"),
                    NameOverride = "Backpack",
                    NameToOrderByOverride = "!",
                    DescriptionOverride = "",
                    CategoryOverride = ModAPI.FindCategory("1922 The Great Offensive"),
                    ThumbnailOverride = ModAPI.LoadSprite("imp back ic.png"),
                    AfterSpawn = (Instance) =>
                    {
                        Instance.GetComponent<SpriteRenderer>().sprite = ModAPI.LoadSprite("imp back.png", 1f); 
                        ArmorBehaviour armor = Instance.AddComponent<ArmorBehaviour>();
                        armor.stabResistance = 15f;
                        armor.armorPiece = "UpperBody";
                        armor.armorTier = 1;
                        Instance.GetComponent<PhysicalBehaviour>().InitialMass = 0.01f;
                        Instance.GetComponent<PhysicalBehaviour>().TrueInitialMass = 0.01f;
                        Instance.FixColliders();
                    }
                }
            );

            ModAPI.Register(
                new Modification()
                {
                    OriginalItem = ModAPI.FindSpawnable("Stick"),
                    NameOverride = "Flag of 'Kingdom of Greece'",
                    NameToOrderByOverride = "!",
                    DescriptionOverride = "Megali Idea will be real!.",
                    CategoryOverride = ModAPI.FindCategory("1922 The Great Offensive"),
                    ThumbnailOverride = ModAPI.LoadSprite("pastimp flag.png"),
                    AfterSpawn = (Instance) =>
                    {
                        Instance.GetComponent<SpriteRenderer>().sprite = ModAPI.LoadSprite("pastimp flag prop col.png", 1f); 
                        AudioSource AS = Instance.AddComponent<AudioSource>();
                        AS.loop = false;
                        AS.clip = ModAPI.LoadSound("hood.mp3");
                        foreach (var c in Instance.GetComponents<Collider2D>())
                        {
                            GameObject.Destroy(c);
                        }
                        if (Instance.GetComponent<DoorBehaviour>() == null)
                        {
                            Instance.AddComponent(typeof(DoorBehaviour));
                        }
                        var Door = Instance.GetComponent<DoorBehaviour>();
                        Door.A = ModAPI.LoadSprite("pastimp flag prop.png");
                        Door.B = ModAPI.LoadSprite("pastimp flag prop off.png");
                        Instance.AddComponent<UseEventTrigger>().Action = () =>
                        {
                            AS.Play();
                            Instance.GetComponent<PhysicalBehaviour>().RefreshOutline();
                        };
                        Instance.GetComponent<PhysicalBehaviour>().Properties = ModAPI.FindPhysicalProperties("Wood");
                        Instance.FixColliders();
                    }
                }
            );

            ModAPI.Register(
                new Modification()
                {
                    OriginalItem = ModAPI.FindSpawnable("Human"),
                    NameOverride = "Greek Soldier",
                    DescriptionOverride = "", 
                    CategoryOverride = ModAPI.FindCategory("1922 The Great Offensive"), 
                    ThumbnailOverride = ModAPI.LoadSprite("pastimp s ic.png"), 
                    AfterSpawn = (Instance) => 
                    {
                        var skin = ModAPI.LoadTexture("pastimp s.png");
                        Instance.GetComponent<PersonBehaviour>().SetBodyTextures(skin);
                        var person = Instance.GetComponent<PersonBehaviour>();
                        GameObject Limb2 = person.Limbs[1].gameObject;
                        Limb2.GetComponent<SpriteRenderer>().sprite = ModAPI.LoadSprite("pastimp upb.png");
                        Limb2.GetComponent<SpriteRenderer>().material.SetTexture("_FleshTex", ModAPI.LoadSprite("flesh upb.png").texture);
                        Limb2.GetComponent<SpriteRenderer>().material.SetTexture("_BoneTex", ModAPI.LoadSprite("bone upb.png").texture);
                        GameObject Limb4 = person.Limbs[4].gameObject;
                        Limb4.GetComponent<SpriteRenderer>().sprite = ModAPI.LoadSprite("pastimp s leg.png");
                        Limb4.GetComponent<SpriteRenderer>().material.SetTexture("_FleshTex", ModAPI.LoadSprite("pastimp lgore.png").texture);
                        Limb4.GetComponent<SpriteRenderer>().material.SetTexture("_BoneTex", ModAPI.LoadSprite("pastimp lbone.png").texture);
                        GameObject Limb7 = person.Limbs[7].gameObject;
                        Limb7.GetComponent<SpriteRenderer>().sprite = ModAPI.LoadSprite("pastimp s leg.png");
                        Limb7.GetComponent<SpriteRenderer>().material.SetTexture("_FleshTex", ModAPI.LoadSprite("pastimp lgore.png").texture);
                        Limb7.GetComponent<SpriteRenderer>().material.SetTexture("_BoneTex", ModAPI.LoadSprite("pastimp lbone.png").texture);
                    }
                }
            );

            ModAPI.Register(
                new Modification()
                {
                    OriginalItem = ModAPI.FindSpawnable("Human"), 
                    NameOverride = "Greek Officer", 
                    DescriptionOverride = "",
                    CategoryOverride = ModAPI.FindCategory("1922 The Great Offensive"), 
                    ThumbnailOverride = ModAPI.LoadSprite("pastimp c ic.png"), 
                    AfterSpawn = (Instance) =>
                    {
                        var skin = ModAPI.LoadTexture("pastimp c.png");
                        Instance.GetComponent<PersonBehaviour>().SetBodyTextures(skin);
                        var person = Instance.GetComponent<PersonBehaviour>();
                        GameObject Limb2 = person.Limbs[1].gameObject;
                        Limb2.GetComponent<SpriteRenderer>().sprite = ModAPI.LoadSprite("pastimp upb.png");
                        Limb2.GetComponent<SpriteRenderer>().material.SetTexture("_FleshTex", ModAPI.LoadSprite("flesh upb.png").texture);
                        Limb2.GetComponent<SpriteRenderer>().material.SetTexture("_BoneTex", ModAPI.LoadSprite("bone upb.png").texture);
                        GameObject Limb4 = person.Limbs[4].gameObject;
                        Limb4.GetComponent<SpriteRenderer>().sprite = ModAPI.LoadSprite("pastimp c leg.png");
                        Limb4.GetComponent<SpriteRenderer>().material.SetTexture("_FleshTex", ModAPI.LoadSprite("pastimp lgore.png").texture);
                        Limb4.GetComponent<SpriteRenderer>().material.SetTexture("_BoneTex", ModAPI.LoadSprite("pastimp lbone.png").texture);
                        GameObject Limb7 = person.Limbs[7].gameObject;
                        Limb7.GetComponent<SpriteRenderer>().sprite = ModAPI.LoadSprite("pastimp c leg.png");
                        Limb7.GetComponent<SpriteRenderer>().material.SetTexture("_FleshTex", ModAPI.LoadSprite("pastimp lgore.png").texture);
                        Limb7.GetComponent<SpriteRenderer>().material.SetTexture("_BoneTex", ModAPI.LoadSprite("pastimp lbone.png").texture);
                    }
                }
            );

            ModAPI.Register(
                new Modification()
                {
                    OriginalItem = ModAPI.FindSpawnable("Human"), 
                    NameOverride = "Greek General",
                    DescriptionOverride = "",
                    CategoryOverride = ModAPI.FindCategory("1922 The Great Offensive"), 
                    ThumbnailOverride = ModAPI.LoadSprite("pastimp g ic.png"), 
                    AfterSpawn = (Instance) => 
                    {
                        var skin = ModAPI.LoadTexture("pastimp g.png");
                        Instance.GetComponent<PersonBehaviour>().SetBodyTextures(skin);
                        var person = Instance.GetComponent<PersonBehaviour>();
                        GameObject Limb2 = person.Limbs[1].gameObject;
                        Limb2.GetComponent<SpriteRenderer>().sprite = ModAPI.LoadSprite("pastimp c upb.png");
                        Limb2.GetComponent<SpriteRenderer>().material.SetTexture("_FleshTex", ModAPI.LoadSprite("flesh upb.png").texture);
                        Limb2.GetComponent<SpriteRenderer>().material.SetTexture("_BoneTex", ModAPI.LoadSprite("bone upb.png").texture);
                        GameObject Limb4 = person.Limbs[4].gameObject;
                        Limb4.GetComponent<SpriteRenderer>().sprite = ModAPI.LoadSprite("pastimp g leg.png");
                        Limb4.GetComponent<SpriteRenderer>().material.SetTexture("_FleshTex", ModAPI.LoadSprite("pastimp lgore.png").texture);
                        Limb4.GetComponent<SpriteRenderer>().material.SetTexture("_BoneTex", ModAPI.LoadSprite("pastimp lbone.png").texture);
                        GameObject Limb7 = person.Limbs[7].gameObject;
                        Limb7.GetComponent<SpriteRenderer>().sprite = ModAPI.LoadSprite("pastimp g leg.png");
                        Limb7.GetComponent<SpriteRenderer>().material.SetTexture("_FleshTex", ModAPI.LoadSprite("pastimp lgore.png").texture);
                        Limb7.GetComponent<SpriteRenderer>().material.SetTexture("_BoneTex", ModAPI.LoadSprite("pastimp lbone.png").texture);
                    }
                }
            );

            ModAPI.Register(
                new Modification()
                {
                    OriginalItem = ModAPI.FindSpawnable("Human"),
                    NameOverride = "George II - Greek King", 
                    DescriptionOverride = "We will take back Constantinople", 
                    CategoryOverride = ModAPI.FindCategory("1922 The Great Offensive"), 
                    ThumbnailOverride = ModAPI.LoadSprite("pastimp imp t ic.png"), 
                    AfterSpawn = (Instance) => 
                    {
                        var skin = ModAPI.LoadTexture("pastimp imp t.png");
                        Instance.GetComponent<PersonBehaviour>().SetBodyTextures(skin);
                        var person = Instance.GetComponent<PersonBehaviour>();
                        GameObject Limb = person.Limbs[0].gameObject;
                        Limb.GetComponent<SpriteRenderer>().sprite = ModAPI.LoadSprite("pastimp imp t h.png");
                        Limb.GetComponent<SpriteRenderer>().material.SetTexture("_FleshTex", ModAPI.LoadSprite("headgore.png").texture);
                        Limb.GetComponent<SpriteRenderer>().material.SetTexture("_BoneTex", ModAPI.LoadSprite("grl skull.png").texture);
                        AudioSource AS = Instance.AddComponent<AudioSource>();
                        AS.loop = false;
                        AS.clip = ModAPI.LoadSound("hair.mp3");

                        if (Limb.GetComponent<DoorBehaviour>() == null)
                        {
                            Limb.AddComponent(typeof(DoorBehaviour));
                        }
                        var Door = Limb.GetComponent<DoorBehaviour>();
                        Door.A = ModAPI.LoadSprite("pastimp imp t h.png");
                        Door.B = ModAPI.LoadSprite("pastimp imp t h off.png");
                        Limb.AddComponent<UseEventTrigger>().Action = () =>
                        {
                            AS.Play();
                            Limb.GetComponent<PhysicalBehaviour>().RefreshOutline();
                        };
                        GameObject Limb3 = person.Limbs[3].gameObject;
                        Limb3.GetComponent<SpriteRenderer>().sprite = ModAPI.LoadSprite("pastimp imp t lowb.png");
                        Limb3.GetComponent<SpriteRenderer>().material.SetTexture("_FleshTex", ModAPI.LoadSprite("flesh lowb.png").texture);
                        Limb3.GetComponent<SpriteRenderer>().material.SetTexture("_BoneTex", ModAPI.LoadSprite("bone lowb.png").texture);
                    }
                }
            );

            ModAPI.Register(
                new Modification()
                {
                    OriginalItem = ModAPI.FindSpawnable("Sword"),
                    NameOverride = "Sword",
                    NameToOrderByOverride = "!",
                    DescriptionOverride = "",
                    CategoryOverride = ModAPI.FindCategory("1922 The Great Offensive"),
                    ThumbnailOverride = ModAPI.LoadSprite("imp saber ic.png"),
                    AfterSpawn = (Instance) =>
                    {
                        Instance.GetComponent<SpriteRenderer>().sprite = ModAPI.LoadSprite("imp saber.png", 1f); 
                    }
                }
            );

        }
    }
}
