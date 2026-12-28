RWStructuredBuffer<uint> b : register(u1);
RWTexture2D<float> rt : register(u2);

struct PS_IN
{
	noperspective float4 sv_position : SV_Position;
	nointerpolation uint idx : IDX;
};

float4 main(PS_IN i) : SV_Target
{
	float t0 = asfloat(b[i.idx]);
	b[i.idx] = 5;
	uint4 t1 = (uint4)i.sv_position.xyyy;
	float t2 = rt[t1.xy];
	rt[t1.xy] = 2;
	uint t3 = i.idx + 1;
	uint t4;
	InterlockedAdd(b[t3], 3, t4);
	return float4(t0, t2, (float)t4, (float)(b[t3]));
}
