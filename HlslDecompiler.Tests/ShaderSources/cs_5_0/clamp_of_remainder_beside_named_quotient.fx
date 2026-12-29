cbuffer C : register(b0)
{
	uint2 size;
};

Texture2D src;
RWTexture2D<float4> dst : register(u0);

groupshared float4 g0[18][18];

struct CS_IN
{
	uint3 sv_groupid : SV_GroupID;
	uint3 sv_groupthreadid : SV_GroupThreadID;
};

[numthreads(64, 1, 1)]
void main(CS_IN i)
{
	int2 t0 = (i.sv_groupid.xy * 16) - 1;
	int2 t1 = size - 1;
	[loop]
	for (uint j = i.sv_groupthreadid.x; j < 324; j += 64) {
		int t3 = j / 18;
		g0[t3][j % 18] = src.Load(int3(clamp(t0 + int2(j % 18, t3), 0, t1), 0));
	}
	GroupMemoryBarrierWithGroupSync();
	dst[i.sv_groupthreadid.xy] = g0[0][i.sv_groupthreadid.x];
}
