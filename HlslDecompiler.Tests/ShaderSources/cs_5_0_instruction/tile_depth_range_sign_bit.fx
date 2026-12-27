Texture2D<float> depth;
RWTexture2D<uint> depthMin : register(u0);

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
		r0.x = g0;
		r0.y = g1;
		r0.y = (r0.x == r0.y) ? -1 : 0;
		r0.y = r0.y & -2147483648;
		r0.x = r0.y | r0.x;
		depthMin[i.sv_groupid.xy] = r0.x;
	}
}
