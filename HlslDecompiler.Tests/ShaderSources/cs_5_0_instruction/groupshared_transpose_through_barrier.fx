Texture2D<float> Src;
RWTexture2D<float> Dst : register(u0);

groupshared float g0[16][17];

struct CS_IN
{
	uint3 sv_groupid : SV_GroupID;
	uint3 sv_groupthreadid : SV_GroupThreadID;
	uint3 sv_dispatchthreadid : SV_DispatchThreadID;
};

[numthreads(16, 16, 1)]
void main(CS_IN i)
{
	int4 r0;
	int4 r1;
	r0.xy = i.sv_dispatchthreadid.xy;
	r0.zw = int2(0, 0);
	r0.x = asint(Src.Load(r0.xyz).x);
	r0.yz = i.sv_groupthreadid.xy << int2(2, 2);
	g0[i.sv_groupthreadid.y][(uint)(r0.y).x / 4 + 0] = asfloat(r0.x);
	GroupMemoryBarrierWithGroupSync();
	r0.x = asint(g0[i.sv_groupthreadid.x][(uint)(r0.z).x / 4 + 0]);
	r1 = i.sv_groupid.yxxx * int4(16, 16, 16, 16) + i.sv_groupthreadid.xyyy;
	Dst[r1.xy] = asfloat(r0.x);
}
