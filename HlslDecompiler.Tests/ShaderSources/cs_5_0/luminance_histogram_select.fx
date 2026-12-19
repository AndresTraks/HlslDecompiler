cbuffer C : register(b0)
{
	uint2 size;
	float minLog;
	float invRange;
	float adapt;
};

Texture2D hdr;
RWStructuredBuffer<uint> hist : register(u0);
RWStructuredBuffer<float> exposure : register(u1);

groupshared uint g0[256];

struct CS_IN
{
	uint sv_groupindex : SV_GroupIndex;
	uint3 sv_dispatchthreadid : SV_DispatchThreadID;
};

[numthreads(16, 16, 1)]
void main(CS_IN i)
{
	g0[i.sv_groupindex] = 0;
	GroupMemoryBarrierWithGroupSync();
	if (all(i.sv_dispatchthreadid.xy < size)) {
		float t0 = dot(hdr.Load(int3(i.sv_dispatchthreadid.xy, 0)).xyz, float3(0.212599993, 0.715200007, 0.0722000003));
		InterlockedAdd(g0[t0 < 0.0000999999975 ? 0 : (uint)(254 * saturate((log2(t0) - minLog) * invRange) + 1)], 1);
	}
	GroupMemoryBarrierWithGroupSync();
	InterlockedAdd(hist[i.sv_groupindex], g0[i.sv_groupindex]);
	if (i.sv_groupindex == 0) {
		float t1 = 0;
		for (uint t2 = 1; t2 < 256; t2 = t2 + 1) {
			t1 = t1 + (float)(g0[t2]) * (float)t2;
		}
		exposure[0] = lerp(exposure[0], exp2(0.00393700786 * (t1 / max(256 - (float)(g0[0]), 1) - 1) / invRange + minLog), adapt);
	}
}
