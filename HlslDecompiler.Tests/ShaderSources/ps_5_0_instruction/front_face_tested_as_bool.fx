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
	float4 o;

	int4 r0;
	int r1;
	r0 = (uint4)i.sv_position.xyyy;
	InterlockedMax(stats[0], (uint)i.sv_primitiveid);
	if (i.sv_isfrontface == 0) {
		r1 = i.sv_sampleindex + 1;
		InterlockedAdd(stats[r1.x], 1);
	}
	r1 = asint(minDepth[r0.xw].x);
	r1 = asint(min(asfloat(r1.x), i.sv_position.z));
	minDepth[r0.xy] = asfloat(r1.x);
	o = (i.sv_isfrontface != 0) ? float4(1, 1, 1, 1) : float4(0.5, 0.5, 0.5, 0.5);

	return o;
}
