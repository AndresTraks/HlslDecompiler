cbuffer Params : register(b0)
{
	uint2 size;
	float minLogLum;
	float invLogRange;
};

Texture2D source;
RWTexture2D<float4> target : register(u0);
RWStructuredBuffer<uint> histogram : register(u1);
RWByteAddressBuffer counters : register(u2);

groupshared uint g0[64];

struct CS_IN
{
	uint sv_groupindex : SV_GroupIndex;
	uint3 sv_dispatchthreadid : SV_DispatchThreadID;
};

[numthreads(8, 8, 1)]
void main(CS_IN i)
{
	g0[i.sv_groupindex] = 0;
	GroupMemoryBarrierWithGroupSync();
	if (all(i.sv_dispatchthreadid.xy < size)) {
		float3 t0 = source.Load(int3(i.sv_dispatchthreadid.xy, 0)).xyz;
		float t1 = dot(t0, float3(0.212599993, 0.715200007, 0.0722000003));
		InterlockedAdd(g0[t1 < 0.0000999999975 ? 0 : (uint)(62 * saturate((log2(t1) - minLogLum) * invLogRange) + 1)], 1);
		target[i.sv_dispatchthreadid.xy] = float4(lerp(target[i.sv_dispatchthreadid.xy].xyz, t0, 0.100000001), 1);
	}
	GroupMemoryBarrierWithGroupSync();
	uint t2 = g0[i.sv_groupindex];
	if (t2 != 0) {
		InterlockedAdd(histogram[i.sv_groupindex], t2);
	}
	if (i.sv_groupindex == 0) {
		uint t3;
		counters.InterlockedAdd(0, 1, t3);
		counters.Store(t3 * 4 + 4, i.sv_dispatchthreadid.x | (i.sv_dispatchthreadid.y << 16));
	}
}
