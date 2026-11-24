float bias;

Texture2D<float> depth;
RWStructuredBuffer<uint> bounds : register(u0);

groupshared uint g0[64];
groupshared int g1[64];

struct CS_IN
{
	uint sv_groupindex : SV_GroupIndex;
	uint3 sv_dispatchthreadid : SV_DispatchThreadID;
};

[numthreads(64, 1, 1)]
void main(CS_IN i)
{
	int4 r0;
	int2 r1;
	r0.xy = i.sv_dispatchthreadid.xy;
	r0.zw = int2(0, 0);
	r0.x = asint(depth.Load(r0.xyz).x);
	g0[i.sv_groupindex.x] = r0.x;
	r0.x = asint(min(asfloat(r0.x), bias));
	r0.x = ~r0.x;
	g1[i.sv_groupindex.x] = r0.x;
	GroupMemoryBarrierWithGroupSync();
	r0.x = i.sv_groupindex.x ^ 1;
	r0.y = g0[r0.x];
	GroupMemoryBarrierWithGroupSync();
	r1.x = i.sv_groupindex.x;
	r1.y = 0;
	InterlockedMax(g0[r1.x], (uint)r0.y);
	GroupMemoryBarrierWithGroupSync();
	r0.x = g1[r0.x];
	r0.x = ~r0.x;
	r0.x = asint(saturate(asfloat(r0.x) + -0.00100000005));
	r0.x = f32tof16(asfloat(r0.x));
	r0.y = g0[i.sv_groupindex.x];
	r0.y = f32tof16(asfloat(r0.y));
	r0.x = r0.y * 65536 + r0.x;
	bounds[i.sv_dispatchthreadid.x] = r0.x;
}
