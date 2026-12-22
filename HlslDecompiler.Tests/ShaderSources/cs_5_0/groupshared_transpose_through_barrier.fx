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
	g0[i.sv_groupthreadid.y][i.sv_groupthreadid.x] = Src.Load(int3(i.sv_dispatchthreadid.xy, 0)).x;
	GroupMemoryBarrierWithGroupSync();
	Dst[16 * i.sv_groupid.yx + i.sv_groupthreadid.xy] = g0[i.sv_groupthreadid.x][i.sv_groupthreadid.y];
}
