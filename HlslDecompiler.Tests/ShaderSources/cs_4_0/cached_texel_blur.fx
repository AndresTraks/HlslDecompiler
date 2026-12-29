cbuffer Blur : register(b0)
{
	float4 weights;
	uint width;
};

Texture2D source;
RWStructuredBuffer<float4> output : register(u0);

groupshared float4 g0[64];

struct CS_IN
{
	uint sv_groupindex : SV_GroupIndex;
	uint3 sv_groupid : SV_GroupID;
};

[numthreads(64, 1, 1)]
void main(CS_IN i)
{
	uint t0 = i.sv_groupid.x * 64 + i.sv_groupindex;
	g0[i.sv_groupindex] = source.Load(int3(t0, i.sv_groupid.y, 0));
	GroupMemoryBarrierWithGroupSync();
	float4 t1 = 0;
	[loop]
	for (uint j = 0; j < 4; j++) {
		float4 t3 = g0[min(j + i.sv_groupindex, 63)];
		t1 += t3 * weights[j];
	}
	output[t0] = t1 / (float)width;
}
