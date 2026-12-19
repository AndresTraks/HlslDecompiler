cbuffer Params : register(b0)
{
	uint2 size;
	float threshold;
	uint step;
};

Texture2D source;
RWTexture2D<float> luminance : register(u0);
RWStructuredBuffer<uint> histogram : register(u1);

groupshared int g0[64];
groupshared float g1[64];

struct CS_IN
{
	uint sv_groupindex : SV_GroupIndex;
	uint3 sv_groupid : SV_GroupID;
	uint3 sv_groupthreadid : SV_GroupThreadID;
};

[numthreads(8, 8, 1)]
void main(CS_IN i)
{
	uint2 t0 = 8 * i.sv_groupid.xy + i.sv_groupthreadid.xy;
	float t1 = dot(source.Load(int3(t0, 0)).xyz, float3(0.212599993, 0.715200007, 0.0722000003));
	g1[i.sv_groupindex] = t1;
	g0[i.sv_groupindex] = threshold < t1 ? 1 : 0;
	GroupMemoryBarrierWithGroupSync();
	for (uint t2 = 32; t2 > 0; t2 = t2 >> 1) {
		if (i.sv_groupindex < t2) {
			uint t3 = t2 + i.sv_groupindex;
			g1[i.sv_groupindex] = g1[i.sv_groupindex] + g1[t3];
			g0[i.sv_groupindex] = g0[i.sv_groupindex] + g0[t3];
		}
		GroupMemoryBarrierWithGroupSync();
	}
	if (i.sv_groupindex == 0) {
		luminance[i.sv_groupid.xy] = 0.015625 * g1[0];
		uint t4 = g0[0];
		InterlockedAdd(histogram[min(t4, 63)], 1);
	}
	if (all(t0 < size) && step == 0) {
		luminance[t0] = t1;
	}
}
