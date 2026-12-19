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
	int4 r0;
	int3 r1;
	g0[i.sv_groupindex.x] = 0;
	GroupMemoryBarrierWithGroupSync();
	r0.xy = (i.sv_dispatchthreadid.xy < size.xy) ? -1 : 0;
	r0.x = r0.y & r0.x;
	if (r0.x != 0) {
		r0.xy = i.sv_dispatchthreadid.xy;
		r0.zw = int2(0, 0);
		r0.xyz = asint(source.Load(r0.xyz).xyz);
		r0.w = asint(dot(asfloat(r0.xyz), float3(0.212599993, 0.715200007, 0.0722000003)));
		r1.x = (asfloat(r0.w) < 0.0000999999975) ? -1 : 0;
		r0.w = asint(log2(asfloat(r0.w)));
		r0.w = asint(asfloat(r0.w) + -(minLogLum));
		r0.w = asint(saturate(asfloat(r0.w) * invLogRange));
		r0.w = asint(asfloat(r0.w) * 62 + 1);
		r0.w = (uint)asfloat(r0.w);
		r1.x = (r1.x != 0) ? 0 : r0.w;
		r1.y = 0;
		InterlockedAdd(g0[r1.x], 1);
		r1 = asint(target[i.sv_dispatchthreadid.xy].xyz);
		r0.xyz = asint(asfloat(r0.xyz) + -(asfloat(r1.xyz)));
		r0.xyz = asint(asfloat(r0.xyz) * float3(0.100000001, 0.100000001, 0.100000001) + asfloat(r1.xyz));
		r0.w = 1065353216;
		target[i.sv_dispatchthreadid.xy] = asfloat(r0);
	}
	GroupMemoryBarrierWithGroupSync();
	r0.x = g0[i.sv_groupindex.x];
	if (r0.x != 0) {
		r1.x = i.sv_groupindex.x;
		r1.y = 0;
		InterlockedAdd(histogram[r1.x], r0.x);
	}
	if (i.sv_groupindex.x == 0) {
		counters.InterlockedAdd(0, 1, r0.x);
		r0.x = r0.x << 2;
		r0.x = r0.x + 4;
		r0.y = i.sv_dispatchthreadid.y << 16;
		r0.y = r0.y | i.sv_dispatchthreadid.x;
		counters.Store(r0.x, r0.y);
	}
}
