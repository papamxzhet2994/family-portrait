using UnityEngine;
using static UnityEngine.Vector3;

namespace FamilyPortrait.Cinematics
{
    internal sealed partial class IntroAlbumPresentActing
    {
        AlbumSleeveContact photoSleeve;
        Vector3 photoGripCentre,photoGripAxis;
        float photoGripRadius;
        float photoFingerWeight;

        void PortraitBalance()
        {
            if(seconds<190.5f)return;
            float close=Pulse(195.36f,198.61f,209.16f,212.64f);
            float straighten=Pulse(192.78f,194.65f,208.22f,209.72f);
            float accept=Pulse(198.48f,200.21f,208.61f,211.45f);
            float lean=Pulse(193.47f,197.67f,209.48f,212.5f);
            // Settle over one leg. Re-solve both ankles from their planted marks.
            Sonya.ShiftInSeat(new Vector3(.015f,-.009f,-.014f)*close);
            Adam.ShiftInSeat(new Vector3(-.022f,.005f,-.005f)*accept);
            Elena.ShiftInSeat(new Vector3(.021f,-.011f,.006f)*lean);
            Viktor.ShiftInSeat(new Vector3(-.036f,-.008f,-.026f)*lean);
            Sonya.Bend(2.1f*close,4*close,5.1f*close);
            Adam.Bend(-4.3f*straighten,4*straighten,-2.8f*accept);
            Elena.Bend(-2.2f*lean,4*lean,2.7f*lean);
            Viktor.Bend(2.8f*lean,-4*lean,-4.2f*lean);
        }

        void PortraitHands()
        {
            if(seconds<192.4f)return;
            // Viktor eases his right arm behind Elena as she smooths her cuff.
            float pair=Pulse(193.74f,197.07f,209.68f,212.67f);
            float offer=Pulse(195.76f,198.24f,210.14f,213.69f);
            var pocket=Sonya.Hips.position+Sonya.Side*.195f+Sonya.Front*.086f+up*.034f;
            Sonya.Right.Hand(pocket,down+Sonya.Front*.17f,-Sonya.Side,.32f,pair,
                elbowGuide:Sonya.Side*.45f-Sonya.Front);
            Adam.Right.Hand(Adam.Right.A.position+new Vector3(.045f,-.449f,-.185f),
                down+right*.28f+back*.62f,right,.29f,offer,elbowGuide:forward+right*.12f);
            var backOfWaist=Elena.Hips.position+up*.232f-Elena.Front*.096f+right*.097f;
            Viktor.Right.Hand(backOfWaist,Viktor.Side+down*.25f,Viktor.Front,.24f,pair,
                elbowGuide:down+forward*.42f+right*.18f);
            var fold=Elena.Hips.position+Elena.Front*.205f+up*.101f;
            var side=Elena.Side;
            float first=Pulse(197.49f,199.63f,209.06f,210.85f);
            float second=Pulse(198.22f,200.52f,208.79f,210.17f);
            float rub=Pulse(201.25f,202.52f,203.11f,204.23f);
            Elena.Left.Hand(fold-side*.083f,side-down*.08f,-Elena.Front,.3f,first,
                elbowGuide:down-side*.69f-Elena.Front*.17f);
            Elena.Right.Hand(fold+side*(.053f+.018f*rub)+Elena.Front*.05f+up*.029f,
                -side+down*.29f,-Elena.Front,.22f,second,elbowGuide:down+side*.78f-Elena.Front*.14f);
        }

        // The sister gently takes Adam's near forearm from the outside.
        // Both shoulders stay down and the elbow is never lifted to chest height.
        void SonyaPhotoGesture(float contact)
        {
            var arm=Sonya.Left;
            var outside=-Sonya.Side;
            float ready=E(54.5f,56.5f);
            if(ready>0)
            {
                var relaxed=arm.A.position+outside*.055f-Sonya.Front*.100f-up*.416f;
                arm.Hand(relaxed,down+outside*.12f,-outside,.09f,ready,
                    elbowGuide:down+outside*.20f-Sonya.Front*.40f);
            }
            if(contact<=0)return;
            var other=Adam.Right;
            var along=(other.End.position-other.B.position).normalized;
            var centre=other.B.position+along*.115f;
            // Come over the forearm so the little finger clears its thicker elbow end.
            var outward=ProjectOnPlane(Adam.Front+Adam.Side*.217f,along).normalized;
            var point=centre+outward*.033f;
            var normal=outward;
            if(!photoSleeve)photoSleeve=parent.gameObject.AddComponent<AlbumSleeveContact>();
            if(photoSleeve.TryHit(adamBody,centre,outward,out var fabric,out var fabricNormal))
            {
                point=fabric;
                normal=Slerp(outward,fabricNormal,.15f).normalized;
            }
            var direction=(right*.88f+down*.14f+back*.46f).normalized;
            var knuckle=point+normal*.017f;
            var finalWrist=knuckle-direction*Distance(arm.End.position,arm.Knuckles);
            var palm=ProjectOnPlane(-normal,direction).normalized;
            float arc=Mathf.Sin(Mathf.PI*contact);
            var wrist=Lerp(arm.End.position,finalWrist,contact)+(Adam.Front*.104f+up*.069f)*arc;
            var handDirection=Slerp((down+outside*.12f).normalized,direction,contact).normalized;
            var palmNormal=Slerp(-outside,palm,contact).normalized;
            var guide=forward+left*.12f+down*.42f;
            // Fit the palm pad *after* limiting wrist flexion. Apply the correction
            // at the elbow, easing it in only where the hand lands on the arm.
            float land=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.63f,1,contact));
            if(land>0)
            {
                var target=finalWrist;
                for(int i=0;i<3;i++)
                {
                    arm.Hand(target,direction,palm,elbowGuide:guide);
                    arm.SoftenPhotoWrist(1);
                    target+=ClampMagnitude(knuckle-arm.Knuckles,.035f)*.85f;
                }
                wrist+=(target-finalWrist)*land;
            }
            arm.Hand(wrist,handDirection,palmNormal,weight:Mathf.SmoothStep(0,1,Mathf.Clamp01(contact/.6f)),elbowGuide:guide);
            photoFingerWeight=contact;
            photoGripCentre=centre;photoGripAxis=along;
            photoGripRadius=ProjectOnPlane(point-centre,along).magnitude;
        }

        void FinishPortraitHands()
        {
            float weight=Beat(61.72f,63.15f,66.45f,68.3f);
            if(weight<=0)return;
            Elena.Left.RelaxPortraitHand(weight);Elena.Right.RelaxPortraitHand(weight);
            Viktor.Left.RelaxPortraitHand(weight);Viktor.Right.RelaxPortraitHand(weight);
            Adam.Left.RelaxPortraitHand(weight*.75f);
            Sonya.Right.RelaxPortraitHand(weight);
        }
        void FinishSonyaPhotoGesture()
        {
            if(photoFingerWeight>0)
            {
                Sonya.Left.SoftenPhotoWrist(photoFingerWeight);
                Sonya.Left.Digits.CuppedForearmHold(photoGripCentre,photoGripAxis,Sonya.Left.PhotoHandAxis,photoGripRadius,photoFingerWeight);
            }
        }
    }
}
