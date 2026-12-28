RWTexture2D<float> minDepth : register(u1);
RWBuffer<uint> stats : register(u2);

struct PS_IN
{
	noperspective float4 sv_position : SV_Position;
	nointerpolation uint sv_primitiveid : SV_PrimitiveID;
	bool sv_isfrontface : SV_IsFrontFace;
	nointerpolation uint sv_sampleindex : SV_SampleIndex;
};

float4 main(PS_IN i) : SV_Target
{
	uint2 t0 = (uint2)i.sv_position.xy;
	InterlockedMax(stats[0], i.sv_primitiveid);
	if (!i.sv_isfrontface) {
		InterlockedAdd(stats[i.sv_sampleindex + 1], 1);
	}
	minDepth[t0] = min(minDepth[t0], i.sv_position.z);
	return i.sv_isfrontface ? 1.0 : 0.5;
}
