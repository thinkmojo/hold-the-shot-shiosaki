using UnityEngine;

[CreateAssetMenu(menuName="Shiosaki/Field assignment tuning",fileName="FieldTuning")]
public sealed class HarborTuning : ScriptableObject {
    [Header("Cast at the waterline")]
    [Min(50)] public float adultLengthMetres=224;
    [Min(50)] public float rayWingspanMetres=216;
    [Min(25)] public float calfLengthMetres=79;
    [Tooltip("Seconds until the bridge acts on a flag seen in the live report.")] [Range(.2f,6)] public float bridgeResponseSeconds=1.6f;
    [Tooltip("Time spread across the deck crew's reactions.")] [Range(.1f,1.5f)] public float crowdReactionSpread=.3f;
    [Header("Maritime weather")]
    [Range(.4f,2.6f)] public float seaFogDensity=1.53f;
    [Range(.25f,2)] public float crosswindStrength=1;
    [Range(0,1)] public float squallIntensity=1;
    [Header("Field cameras")]
    [Range(.25f,2)] public float handheldSway=1;
    [Range(1.5f,3.6f)] public float tapeTelephotoDegrees=1.9f;
    [Range(12,28)] public float tapeWideDegrees=20.7f;
    [Header("Assignment")]
    public int incidentSeed=817;
    public static HarborTuning Read(){
        var stored=Resources.Load<HarborTuning>("FieldTuning");return stored?stored:CreateInstance<HarborTuning>();
    }
}
