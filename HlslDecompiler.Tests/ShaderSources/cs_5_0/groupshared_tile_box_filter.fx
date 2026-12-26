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
	uint2 t0 = (i.sv_groupid.xy * 16) - 1;
	[loop]
	for (uint t1 = 16 * i.sv_groupthreadid.y + i.sv_groupthreadid.x; t1 < 324; t1 += 256) {
		uint t2 = t1 / 18;
		g0[t2][t1 % 18] = inTex.Load(int3(t0 + int2(t1 % 18, t2), 0));
	}
	GroupMemoryBarrierWithGroupSync();
	float4 t3 = 0;
	[unroll]
	for (int i_ = 0; i_ < 3; i_++) {
		[unroll]
		for (int j = 0; j < 3; j++) {
			t3 += g0[i.sv_groupthreadid.y + i_][i.sv_groupthreadid.x + j];
		}
	}
	outTex[16 * i.sv_groupid.xy + i.sv_groupthreadid.xy] = 0.111111112 * t3;
}
