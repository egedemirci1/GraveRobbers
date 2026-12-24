using UnityEngine;

namespace GraveRobbers.Interaction
{
    // Local, deterministic clue prop built into the first generated cemetery.
    internal sealed class GraveLetter : MonoBehaviour
    {
        static readonly string[] Titles =
        {
            "BEKÇİ DEFTERİ · 14 EKİM",
            "SANTRAL TAMİR FİŞİ · 06:12",
            "NERMİN’DEN MEKTUP"
        };
        static readonly string[] Bodies =
        {
            "Taş ocağındaki patlatmadan sonra eski kuyu yeniden ses verdi. Gece vardiyası üç kez çanı duyduğunu yazmış. Kulenin çanı yıllardır yerinde değil. Deftere ‘rüzgâr’ yazmamı istediler. Rüzgârın saati geri çevirdiğini ilk kez görüyorum.",
            "Santral hattı 06:12’de kesildi. Aral, Nermin. İki cep saati teslim edildi: biri gümüş, biri kararmış. İkisi de aynı gece durmuş görünmüyor. Teslim alan imzası yok.",
            "Baba, çanı susturduklarını söylüyorlar ama kaydı dinledim. Son vuruştan sonra hatta biri nefes aldı. Eğer biri saatleri ararsa, ona ikisini de aynı yere koymamasını söyle. Ben santralde kalacağım. Bu son vardiyam."
        };

        internal string Title { get; private set; }
        internal string Body { get; private set; }

        internal static void Place(Transform parent,Material paper,Material ink)
        {
            PlaceOne(parent,0,new Vector3(-1.55f,.78f,.25f),paper,ink);
            PlaceOne(parent,2,new Vector3(-1.55f,.78f,.25f),paper,ink);
            PlaceOne(parent,5,new Vector3(-1.55f,.78f,.25f),paper,ink);
        }

        static void PlaceOne(Transform parent,int grave,Vector3 offset,Material paper,Material ink)
        {
            var post = GameObject.CreatePrimitive(PrimitiveType.Cube);
            post.name = "Mektup kazığı";
            post.transform.SetParent(parent,false);
            post.transform.localPosition = World.GravePit.Center(grave)+offset+Vector3.down*.43f;
            post.transform.localScale = new Vector3(.065f,.72f,.065f);
            post.transform.localRotation = Quaternion.Euler(0,90,0);
            post.GetComponent<Renderer>().sharedMaterial = ink;
            post.GetComponent<Collider>().enabled = false;

            var board = GameObject.CreatePrimitive(PrimitiveType.Cube);
            board.name = "Mezarlık notu";
            board.transform.SetParent(parent,false);
            board.transform.localPosition = World.GravePit.Center(grave)+offset;
            board.transform.localRotation = Quaternion.Euler(0,90,0);
            board.transform.localScale = new Vector3(.46f,.58f,.045f);
            board.GetComponent<Renderer>().sharedMaterial = paper;
            var note = board.AddComponent<GraveLetter>();
            note.Title = Titles[grave==0 ? 0 : grave==2 ? 1 : 2];
            note.Body = Bodies[grave==0 ? 0 : grave==2 ? 1 : 2];
            var collider = board.GetComponent<BoxCollider>();
            collider.size = new Vector3(1.08f,1.08f,1.1f);
            collider.center = Vector3.zero;
            Lines(board.transform,ink);
        }

        static void Lines(Transform board,Material ink)
        {
            for (int i=0;i<5;i++)
            {
                var line = GameObject.CreatePrimitive(PrimitiveType.Cube);
                line.name = "Yazı izi";
                line.transform.SetParent(board,false);
                line.transform.localPosition = new Vector3(-.02f,.16f-i*.065f,.53f);
                line.transform.localScale = new Vector3(i==0?.29f:.34f,.012f,.16f);
                line.transform.localRotation = Quaternion.identity;
                line.GetComponent<Renderer>().sharedMaterial = ink;
                line.GetComponent<Collider>().enabled = false;
            }
        }
    }
}
