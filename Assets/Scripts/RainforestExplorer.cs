using UnityEngine;

namespace AmazonSurvival
{
    internal sealed partial class RainforestModels
    {
        void Explorer(PlayerSurvival p)
        {
            if(!p.visualRoot || !p.headTransform || !p.bodyTransform || !p.backpackTransform ||
               !p.leftLeg || !p.rightLeg || !p.leftShin || !p.rightShin ||
               !p.leftArm || !p.rightArm || !p.leftForearm || !p.rightForearm) return;
            HideOld(p.visualRoot);
            Mount(p.headTransform,Shape("Explorer portrait",()=>{
                Loft(Skin,Vector3.zero,Up,28,(-.101f,-.049f,0,0),(-.092f,-.036f,.052f,.065f),
                    (-.069f,-.019f,.076f,.085f),(-.032f,-.011f,.088f,.098f),
                    (.007f,-.004f,.094f,.109f),(.034f,.004f,.093f,.107f),
                    (.055f,0,.092f,.112f),(.087f,.005f,.093f,.107f),
                    (.125f,.012f,.079f,.083f),(.151f,.012f,0,0));
                Loft(Hair,Vector3.zero,Up,24,(.071f,.016f,0,0),(.079f,.011f,.099f,.119f),
                    (.118f,.002f,.098f,.108f),(.152f,-.012f,.071f,.081f),(.169f,-.021f,0,0));
                Oval(Hair,0,.052f,-.067f,.092f,.098f,.069f);
                Loft(Skin,new Vector3(0,0,.1f),Up,12,(-.02f,0,0,0),(-.012f,-.011f,.019f,.019f),
                    (-.003f,-.014f,.015f,.022f),(.035f,0,.011f,.012f),(.052f,0,0,0));
                Oval(Lip,0,-.042f,.106f,.027f,.006f,.006f);
                Oval(Dark,0,-.042f,.112f,.023f,.0013f,.001f);
                foreach(int s in new[]{-1,1})
                {
                    Oval(Skin,s*.093f,.003f,-.011f,.016f,.034f,.019f);
                    Oval(Bone,s*.034f,.025f,.098f,.016f,.006f,.006f);
                    Oval(Dark,s*.034f,.025f,.103f,.005f,.005f,.002f);
                    Oval(Hair,s*.036f,.043f,.102f,.022f,.004f,.005f);
                    Oval(Hair,s*.088f,.06f,-.002f,.013f,.044f,.057f);
                }
            }));
            Mount(p.bodyTransform,Shape("Field shirt and harness",()=>{
                Loft(Canvas,Vector3.zero,Up,24,(-.069f,0,0,0),(-.038f,0,.176f,.119f),
                    (.044f,0,.171f,.116f),(.076f,0,.186f,.124f),(.102f,0,.169f,.115f),
                    (.164f,0,.157f,.119f),(.278f,0,.183f,.13f),(.39f,-.005f,.212f,.141f),
                    (.465f,0,.23f,.113f),(.51f,0,.163f,.096f),(.542f,0,.071f,.073f),(.545f,0,0,0));
                Oval(Skin,0,.564f,0,.068f,.113f,.071f);
                Oval(Denim,0,-.053f,-.009f,.195f,.12f,.136f);
                Loft(Dark,Vector3.zero,Up,20,(0,0,0,0),(.009f,0,.187f,.132f),
                    (.055f,0,.185f,.128f),(.062f,0,0,0));
                Oval(Iris,0,.034f,.13f,.034f,.024f,.006f);
                foreach(int s in new[]{-1,1})
                {
                    Oval(Denim,s*.129f,.331f,.102f,.025f,.176f,.022f,-6);
                    Oval(Denim,s*.125f,.491f,0,.026f,.025f,.126f);
                    Oval(Canvas,s*.069f,.329f,.131f,.05f,.06f,.012f);
                    Oval(Moss,s*.069f,.367f,.142f,.052f,.015f,.009f);
                }
                for(int i=0;i<5;i++) Oval(Dark,0,.174f+i*.061f,.138f,.006f,.006f,.004f);
            }));
            Mount(p.backpackTransform,Shape("Canvas trail pack",()=>{
                Loft(Denim,Vector3.zero,Up,16,(-.25f,0,0,0),(-.222f,0,.159f,.098f),
                    (-.146f,0,.177f,.114f),(.104f,0,.175f,.117f),(.193f,0,.153f,.103f),(.218f,0,0,0));
                Oval(Canvas,0,-.067f,-.095f,.128f,.119f,.058f);
                Oval(Moss,0,.116f,-.079f,.154f,.073f,.052f);
                Oval(Canvas,0,.226f,0,.212f,.062f,.071f);
                foreach(int s in new[]{-1,1})
                {
                    Oval(Dark,s*.092f,.23f,0,.017f,.066f,.074f);
                    Oval(Dark,s*.095f,-.04f,-.132f,.013f,.143f,.011f);
                    Oval(Bark,s*.095f,.05f,-.143f,.019f,.023f,.007f);
                }
            }));
            foreach(int s in new[]{-1,1})
            {
                Mount(s<0?p.leftArm:p.rightArm,Shape("Rolled sleeve",()=>{
                    Loft(Canvas,Vector3.zero,Up,14,(-.317f,0,0,0),(-.284f,0,.056f,.054f),
                        (-.242f,0,.068f,.071f),(-.215f,0,.061f,.062f),(-.123f,0,.079f,.083f),
                        (-.017f,0,.084f,.091f),(.043f,0,.065f,.065f),(.063f,0,0,0));
                }));
                Mount(s<0?p.leftForearm:p.rightForearm,Shape("Arm and hand "+s,()=>{
                    Loft(Skin,Vector3.zero,Up,14,(-.36f,0,0,0),(-.326f,0,.031f,.047f),(-.267f,0,.029f,.039f),
                        (-.223f,0,.031f,.036f),(-.09f,0,.054f,.056f),(-.021f,0,.052f,.049f),(.047f,0,0,0));
                    Oval(Skin,-s*.025f,-.318f,.036f,.015f,.044f,.017f,-18);
                    for(int i=0;i<4;i++) Oval(Skin,-s*.009f,-.36f,.028f-.019f*i,.014f,.041f-.003f*i,.01f);
                }));
                Mount(s<0?p.leftLeg:p.rightLeg,Shape("Trekking trousers",()=>{
                    Loft(Denim,Vector3.zero,Up,16,(-.49f,0,0,0),(-.426f,0,.073f,.077f),
                        (-.365f,0,.074f,.09f),(-.309f,0,.087f,.096f),(-.181f,0,.094f,.108f),
                        (-.063f,0,.102f,.128f),(.029f,0,.097f,.109f),(.094f,0,0,0));
                }));
                Mount(s<0?p.leftShin:p.rightShin,Shape("Gaiter and hiking boot",()=>{
                    Loft(Denim,Vector3.zero,Up,16,(-.371f,0,0,0),(-.325f,0,.062f,.064f),
                        (-.255f,.012f,.067f,.069f),(-.147f,.018f,.077f,.083f),
                        (-.086f,.008f,.082f,.088f),(.012f,0,.074f,.077f),(.062f,0,0,0));
                    Oval(Bark,0,-.359f,0,.071f,.106f,.082f);
                    Oval(Bark,0,-.405f,.059f,.077f,.057f,.146f);
                    Oval(Dark,0,-.446f,.058f,.081f,.022f,.153f);
                    for(int i=0;i<4;i++) Oval(Denim,0,-.345f-.006f*i,.062f+.018f*i,.048f,.007f,.009f);
                }));
            }
        }
    }
}
