using SixtyFun.Cats.Sound;
using UnityEngine;

namespace SixtyFun.Cats
{
    /// <summary>He and his things (CatsConfig.house): the roller falls out of his hand when he breaks down, and once something has gone up to the attic he has to do without it.</summary>
    public partial class PainterBrain
    {
        /// <summary>It slips out of his hand; when he is himself again he goes and looks for it.</summary>
        public void DropRoller()
        {
            Vector3 to = transform.position - transform.forward * 0.7f; if (!body.Sample(to, 0.4f, out var on)) on = transform.position; HasRoller = false; body.Hold(Tool.None); RollerLoot.Instance.DropAt(on);
        }

        /// <summary>Where the hat is that is not on his head: the crumpled one he threw, or beside him on the floor.</summary>
        public Vector3 HatLies(out bool thrown)
        {
            thrown = State == PainterState.Breakdown && crumpled != null; Vector3 at = thrown ? crumpled.transform.position : transform.position - transform.forward * 0.8f + transform.right * 0.3f; if (thrown) crumpled.SetActive(false);
            at.y = transform.position.y; return body.Sample(at, 0.6f, out var on) ? on : transform.position;
        }

        /// <summary>The cats have carried it off for good.</summary>
        public void Robbed(Thing t)
        {
            Anger = Mathf.Min(2f, Anger + 0.5f); if (t == Thing.Roller) HasRoller = true;
            CatsBus.Say(HeadPoint + Vector3.up * 0.75f, CatsHouse.Cry(t), new Color(0.94f, 0.56f, 0.47f)); body.Face.Shout(0.7f); CatsFoley.Voice("Painter_Shout", 1f);
            if (t == Thing.Roll && !Acting && State != PainterState.Gagged && State != PainterState.Scripted && Carrying == null) { Target = null; body.Halt(); body.Hold(Tool.None); Go(PainterState.Errand); }
            else if (t == Thing.Roll) errandDue = true;
        }
        bool errandDue;

        /// <summary>No paper, no work: to the door for a new roll, and back.</summary>
        void TickErrand(float dt)
        {
            senses.HasNoise = false; var door = SwingingFrontDoor.Instance; if (door == null || door.insidePoint == null || t > C.houseErrand) { body.ClearStuck(); CatsBus.Say(HeadPoint + Vector3.up * 0.7f, "Последний рулон!", new Color(0.96f, 0.93f, 0.86f)); Calm(); return; }
            Vector3 into = door.insidePoint.position - door.transform.position; into.y = 0f; into.Normalize(); Vector3 stand = door.transform.position + into * 0.62f; stand.y = door.insidePoint.position.y;
            if (!body.MoveTo(stand, C.bellRun, 0.2f) && !body.Stuck) { body.Locomotion("Run"); errandAt = t; return; }
            body.Halt(); body.FaceTo(door.transform.position, 500f); float there = t - errandAt; if (there < 0.25f) { body.Clips.Play("Idle", 0.1f); return; }
            if (body.Clips.Current != "DoorPeek") { body.Clips.Play("DoorPeek", 0.1f, 0.9f, true); DemoSound.Play("Door_Rush", door.transform.position + Vector3.up); door.OpenFor(1.8f); }
            else if (body.Clips.Finished) body.Clips.Play("DoorPeek", 0.2f, 0.9f, true);
        }
        float errandAt;
    }
}
