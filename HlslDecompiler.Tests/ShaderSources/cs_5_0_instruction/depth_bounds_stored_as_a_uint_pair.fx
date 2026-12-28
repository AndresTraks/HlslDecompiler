Texture2D<float> depth;
RWByteAddressBuffer bounds : register(u0);

groupshared uint g0;
groupshared uint g1;

struct CS_IN
{
	uint sv_groupindex : SV_GroupIndex;
	uint3 sv_groupid : SV_GroupID;
	uint3 sv_dispatchthreadid : SV_DispatchThreadID;
};

[numthreads(16, 16, 1)]
void main(CS_IN i)
{
	int4 r0;
	int2 r1;
	if (i.sv_groupindex.x == 0) {
		g0 = 2139095039;
		g1 = 0;
	}
	GroupMemoryBarrierWithGroupSync();
	r0.xy = i.sv_dispatchthreadid.xy;
	r0.zw = int2(0, 0);
	r0.x = asint(depth.Load(r0.xyz).x);
	InterlockedMin(g0, (uint)r0.x);
	InterlockedMax(g1, (uint)r0.x);
	GroupMemoryBarrierWithGroupSync();
	if (i.sv_groupindex.x == 0) {
		r0.x = i.sv_groupid.y * 80 + i.sv_groupid.x;
		r0.x = r0.x << 3;
		r1.x = g0;
		r1.y = g1;
		bounds.Store2(r0.x, r1.xy);
	}
}
