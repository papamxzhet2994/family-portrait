using FamilyPortrait.Audio;
using FamilyPortrait.Combat;
using UnityEngine;
using static FamilyPortrait.Enemies.FoeRig;

namespace FamilyPortrait.Enemies
{
    public sealed partial class MrCuddlesBoss
    {
        private const float CastAt = .27f, RollOut = .68f, TugAt = 1.24f, RollBack = .62f;
        private const float CaughtAt = TugAt + RollBack, ButtonEnd = CaughtAt+.36f;
        private const float DiscRadius = .43f;
        private BossCueMesh buttonView;
        private Vector3 rollStart, rollEnd;
        private float rollDistance;
        private bool buttonHit, caught;
        internal static readonly Color Lacquer = new(.52f,.081f,.043f);

        private void AttachButton()
        {
            if (plush != null) buttonView ??= new BossCueMesh(transform,"Cuddles / coat button");
        }

        private Vector3 ButtonSocket => plush != null ? plush["Torso"].TransformPoint(.045f,.18f,.46f)
            : transform.position + Vector3.up*1.48f+transform.forward*.46f;

        private void PinButton()
        {
            var area = Rect.MinMaxRect(arena.min.x+.45f,arena.min.z+.45f,arena.max.x-.45f,arena.max.z-.45f);
            float length = ArenaLine.Travel(area,Flat(origin),Flat(aim),7.65f);
            rollStart = origin + aim*.71f + Vector3.up*DiscRadius;
            rollEnd = origin + aim*length + Vector3.up*DiscRadius;
            rollDistance = Vector3.Distance(rollStart,rollEnd);
            buttonHit = caught = false;
        }

        // The rim and the damage sweep share a path and a clock, including on a
        // long frame that spans the last part of the outward or return journey.
        internal static float ButtonTravel(float age)
        {
            float outward = Mathf.Clamp01((age-CastAt)/RollOut);
            float back = Mathf.Clamp01((age-TugAt)/RollBack);
            return outward*(1.55f-.55f*outward) * (1f-back*(.41f+.59f*back));
        }

        private void RollButton(float age,float dt)
        {
            if (!first && age>=CastAt)
            {
                first = true;
                Stage02Audio.Active?.PlayCuddlesCue(CuddlesSound.RipLeft,rollStart);
                CameraFeedback?.Shake(.045f);
            }
            if (!second && age>=CastAt+RollOut)
            {
                second = true;
                Stage02Audio.Active?.PlayCuddlesCue(CuddlesSound.Stomp,rollEnd);
                shots?.Effects?.PlayCuddlesContact(gameObject,rollEnd-Vector3.up*.39f,-aim,.98f,false);
                CameraFeedback?.Shake(.071f);
            }
            if (!caught && age>=CaughtAt)
            {
                caught = true;
                Stage02Audio.Active?.PlayCuddlesCue(CuddlesSound.Grip,transform.position);
                pendingContacts |= 12;
            }
            if (buttonHit || age<CastAt || age-dt>CaughtAt) return;
            Vector3 from = Vector3.Lerp(rollStart,rollEnd,ButtonTravel(age-dt));
            Vector3 to = Vector3.Lerp(rollStart,rollEnd,ButtonTravel(age));
            if (age>=TugAt && age-dt<TugAt) from = rollEnd;
            const float contact = DiscRadius+.18f;
            if (ArenaLine.DistanceSquaredToSegment(Flat(target.transform.position),Flat(from),Flat(to)) > contact*contact)
                return;
            buttonHit = true;
            target.ApplyDamage(1f,(age>=TugAt ? -aim : aim)*2.65f,gameObject);
            shots?.Effects?.PlayCuddlesContact(gameObject,to,aim,.68f,true);
        }

        private void DrawButton(float age,float progress)
        {
            if (buttonView == null) return;
            if (!visual || !visual.gameObject.activeSelf || state == State.Off)
            {
                buttonView.Clear();
                return;
            }
            Vector3 anchor = ButtonSocket;
            Quaternion seat = plush["Torso"].rotation;
            var form = buttonView.Begin();
            float t = state==State.Warn ? (progress-1f)*CuddlesTiming.Windup(move) : age;
            float peel = move==CuddlesAttack.Button && state is State.Warn or State.Attack
                ? Ease(-.19f,.15f,t)*(1f-Ease(CaughtAt+.12f,ButtonEnd,t)) : 0f;
            if (state==State.Dying) peel=Ease(.26f,.74f,age);
            var position = anchor;
            float radius = .202f;
            Quaternion rotation = seat;
            if (state == State.Dying)
            {
                position += seat*new Vector3(.21f*peel,.08f*peel,.51f*peel);
                rotation *= Quaternion.Euler(24*peel,41*peel,-75*peel);
                radius += .11f*peel;
                float recoil=Ease(0,.26f,age);
                position=Vector3.Lerp(releaseButton,position,recoil)+Vector3.up*(.17f*Mathf.Sin(Mathf.PI*recoil));
                rotation=Quaternion.Slerp(releaseSeat,rotation,recoil);
                if (recoil<1f && (position-anchor).sqrMagnitude>.04f)
                    form.Arc(anchor,(position+anchor)*.5f+Vector3.up*.29f,position,.036f,Cotton,Wool);
                finale.SetSeam(anchor,seat,position,rotation);
            }
            else if (peel>0)
            {
                float roll = ButtonTravel(t);
                float dropped = Ease(.10f,CastAt,t)*(1f-Ease(CaughtAt,CaughtAt+.16f,t));
                var side = Vector3.Cross(Vector3.up,aim);
                var hold = Paw(t<CaughtAt ? 1 : 0)+aim*.19f;
                var wheel = Vector3.Lerp(rollStart,rollEnd,roll);
                float wobble = Beat(t,CastAt+RollOut-.1f,1.08f,TugAt+.13f);
                wheel.y += .135f*Beat(t,CastAt,CastAt+.105f,CastAt+.23f)+wobble*.085f;
                position = Vector3.Lerp(Vector3.Lerp(anchor,hold,peel),wheel,dropped);
                radius = Mathf.Lerp(radius,DiscRadius,peel);
                var spin = Quaternion.LookRotation(side,Vector3.up) *
                    Quaternion.Euler(19f+16f*wobble,6f*Mathf.Sin(roll*12),roll*rollDistance*Mathf.Rad2Deg/DiscRadius);
                rotation = Quaternion.Slerp(seat,spin,peel);
                var pivot = Paw(0);
                float slack = .52f*(1-Ease(.94f,TugAt,t))+.1f;
                var sag = Vector3.Lerp(pivot,position,.47f)-Vector3.up*slack;
                sag.y = Mathf.Max(baseY+.045f,sag.y);
                sag += side*(.23f*slack*Mathf.Sin(t*11));
                form.Arc(pivot,sag,position,.039f*peel,Cotton,Wool,1,16);
                form.Arc(pivot,sag+side*.073f,position,.021f*peel,Wool,Cotton,1,16);
                if (dropped>.99f && CombatVisuals.Density>0 && (t<CastAt+RollOut || t>TugAt))
                {
                    Vector3 skid = wheel-Vector3.up*DiscRadius;
                    for (int j=0;j<CombatVisuals.Details(10);j++)
                    {
                        float f = Mathf.Repeat(t*4.4f+j*.371f,1);
                        var v = skid-aim*(f*(t>=TugAt?-1:1)) + side*(Mathf.Sin(j*2.7f)*.38f*f)
                            + Vector3.up*(.055f+.23f*Mathf.Sin(f*Mathf.PI));
                        float r = .044f*(1-f);
                        form.Chip(v,side*r,Vector3.up*r,aim*(r*2),Cotton,Wool);
                    }
                }
            }
            lastButton=position;
            lastSeat=rotation;
            form.SewnButton(position,rotation,radius,Lacquer,Wool);
            buttonView.Upload();
        }
    }
}
