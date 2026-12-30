using UnityEngine;
using static UnityEngine.Vector3;

namespace FamilyPortrait.Cinematics
{
    internal sealed partial class IntroAlbumPresentActing
    {
        AlbumSleeveContact photoSleeve;
        Vector3 photoFingerDirection,photoFingerInward,photoGripCentre,photoGripAxis;
        float photoGripRadius;
        float photoFingerWeight;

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
            var centre=other.B.position+along*.085f;
            var outward=ProjectOnPlane(Adam.Side*.35f-Adam.Front*.94f,along).normalized;
            var point=centre+outward*.033f;
            var normal=outward;
            if(!photoSleeve)photoSleeve=parent.gameObject.AddComponent<AlbumSleeveContact>();
            if(photoSleeve.TryHit(adamBody,centre,outward,out var fabric,out var fabricNormal))
            {
                point=fabric;
                normal=Slerp(outward,fabricNormal,.15f).normalized;
            }
            // Low, softly bent arm: reach inward and a little down, not up.
            // The hand rests on the outer face, with the cuff entirely clear.
            var finalWrist=point+normal*.111f+Adam.Side*.055f-along*.025f;
            var direction=(-Adam.Side*.50f+along*.65f-normal*.25f).normalized;
            var palm=ProjectOnPlane(-normal,direction).normalized;
            float arc=Mathf.Sin(Mathf.PI*contact);
            var wrist=Lerp(arm.End.position,finalWrist,contact)+(-Adam.Front*.065f+down*.035f)*arc;
            var handDirection=Slerp((down+outside*.12f).normalized,direction,contact).normalized;
            var palmNormal=Slerp(-outside,palm,contact).normalized;
            var guide=down*1.40f+outside*.35f-Sonya.Front*.45f;
            arm.PosePhotoWrist(wrist,handDirection,palmNormal,guide,Mathf.SmoothStep(0,1,Mathf.Clamp01(contact/.22f)));
            photoFingerDirection=handDirection;
            photoFingerInward=-normal;
            photoFingerWeight=contact;
            photoGripCentre=centre;photoGripAxis=along;
            photoGripRadius=ProjectOnPlane(point-centre,along).magnitude;
        }

        // Only the family-photo hold, after both parents' usual FinishPose.
        void FinishParentsPortraitHands()
        {
            float weight=Beat(61.72f,63.15f,66.45f,68.3f);
            if(weight<=0)return;
            Elena.Left.RelaxPortraitHand(weight);Elena.Right.RelaxPortraitHand(weight);
            Viktor.Left.RelaxPortraitHand(weight);Viktor.Right.RelaxPortraitHand(weight);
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