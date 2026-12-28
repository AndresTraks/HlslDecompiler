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
	if (i.sv_groupindex == 0) {
		g0 = 0x7f7fffff;
		g1 = 0;
	}
	GroupMemoryBarrierWithGroupSync();
	float t0 = depth.Load(int3(i.sv_dispatchthreadid.xy, 0));
	InterlockedMin(g0, asuint(t0));
	InterlockedMax(g1, asuint(t0));
	GroupMemoryBarrierWithGroupSync();
	if (i.sv_groupindex == 0) {
		bounds.Store2((80 * i.sv_groupid.y + i.sv_groupid.x) * 8, uint2(g0, g1));
	}
}
