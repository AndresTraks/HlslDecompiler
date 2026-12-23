Texture2D inTex;
RWTexture2D<float4> outTex : register(u0);

groupshared float4 g0[18][18];

struct CS_IN
{
	uint3 sv_groupid : SV_GroupID;
	uint3 sv_groupthreadid : SV_GroupThreadID;
};

[numthreads(16, 16, 1)]
void main(CS_IN i)
{
	int2 t0 = (i.sv_groupid.xy * 16) - 1;
	for (uint t1 = 16 * i.sv_groupthreadid.y + i.sv_groupthreadid.x; t1 < 324; t1 += 256) {
		uint t2 = t1 / 18;
		g0[t2][t1 % 18] = inTex.Load(int3(t0 + int2(t1 % 18, t2), 0));
	}
	GroupMemoryBarrierWithGroupSync();
	int2 t3 = i.sv_groupthreadid.xy + int2(2, 1);
	int2 t4 = int2(t3.x, i.sv_groupthreadid.y + 2);
	int2 t5 = int2(i.sv_groupthreadid.x + 1, t4.y);
	float4 t6 = g0[i.sv_groupthreadid.y][i.sv_groupthreadid.x];
	float4 t7 = g0[i.sv_groupthreadid.y][t5.x];
	float4 t8 = g0[i.sv_groupthreadid.y][t4.x];
	float4 t9 = g0[t5.y][i.sv_groupthreadid.x];
	float4 t10 = g0[t3.y][i.sv_groupthreadid.x];
	outTex[16 * i.sv_groupid.xy + i.sv_groupthreadid.xy] = 0.111111112 * (t6 + t7 + t8 + t10 + g0[t3.y][t5.x] + g0[t3.y][t4.x] + t9 + g0[t5.y][t5.x] + g0[t5.y][t4.x]);
}
