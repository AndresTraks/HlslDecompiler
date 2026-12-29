cbuffer cb : register(b0)
{
	uint n;
};

StructuredBuffer<float4> a : register(t0);
StructuredBuffer<float4> b : register(t1);
RWStructuredBuffer<float4> c : register(u0);

groupshared float g0[8][32];
groupshared float g1[8][32];

struct CS_IN
{
	uint3 sv_groupthreadid : SV_GroupThreadID;
	uint3 sv_dispatchthreadid : SV_DispatchThreadID;
};

[numthreads(8, 8, 1)]
void main(CS_IN i)
{
	int3 r0;
	float4 r1;
	float4 r2;
	float4 r3;
	float4 r4;
	r0.x = i.sv_groupthreadid.x << 4;
	r1 = float4(0, 0, 0, 0);
	r0.y = 0;
	while (true) {
		r0.z = ((uint)r0.y >= n) ? -1 : 0;
		if (r0.z != 0) break;
		r0.z = i.sv_dispatchthreadid.y * n + r0.y;
		r0.z = r0.z + i.sv_groupthreadid.x;
		r2 = a[r0.z];
		g0[i.sv_groupthreadid.y][(uint)(r0.x).x / 4 + 0] = (r2).x;
		g0[i.sv_groupthreadid.y][(uint)(r0.x).x / 4 + 1] = (r2).y;
		g0[i.sv_groupthreadid.y][(uint)(r0.x).x / 4 + 2] = (r2).z;
		g0[i.sv_groupthreadid.y][(uint)(r0.x).x / 4 + 3] = (r2).w;
		r0.z = r0.y + i.sv_groupthreadid.y;
		r0.z = r0.z * n + i.sv_dispatchthreadid.x;
		r2 = b[r0.z];
		g1[i.sv_groupthreadid.y][(uint)(r0.x).x / 4 + 0] = (r2).x;
		g1[i.sv_groupthreadid.y][(uint)(r0.x).x / 4 + 1] = (r2).y;
		g1[i.sv_groupthreadid.y][(uint)(r0.x).x / 4 + 2] = (r2).z;
		g1[i.sv_groupthreadid.y][(uint)(r0.x).x / 4 + 3] = (r2).w;
		GroupMemoryBarrierWithGroupSync();
		r2 = float4(g0[i.sv_groupthreadid.y][0], g0[i.sv_groupthreadid.y][1], g0[i.sv_groupthreadid.y][2], g0[i.sv_groupthreadid.y][3]);
		r3 = float4(g1[0][(uint)(r0.x).x / 4 + 0], g1[0][(uint)(r0.x).x / 4 + 1], g1[0][(uint)(r0.x).x / 4 + 2], g1[0][(uint)(r0.x).x / 4 + 3]);
		r2 = r2 * r3 + r1;
		r3 = float4(g0[i.sv_groupthreadid.y][4], g0[i.sv_groupthreadid.y][5], g0[i.sv_groupthreadid.y][6], g0[i.sv_groupthreadid.y][7]);
		r4 = float4(g1[1][(uint)(r0.x).x / 4 + 0], g1[1][(uint)(r0.x).x / 4 + 1], g1[1][(uint)(r0.x).x / 4 + 2], g1[1][(uint)(r0.x).x / 4 + 3]);
		r2 = r3 * r4 + r2;
		r3 = float4(g0[i.sv_groupthreadid.y][8], g0[i.sv_groupthreadid.y][9], g0[i.sv_groupthreadid.y][10], g0[i.sv_groupthreadid.y][11]);
		r4 = float4(g1[2][(uint)(r0.x).x / 4 + 0], g1[2][(uint)(r0.x).x / 4 + 1], g1[2][(uint)(r0.x).x / 4 + 2], g1[2][(uint)(r0.x).x / 4 + 3]);
		r2 = r3 * r4 + r2;
		r3 = float4(g0[i.sv_groupthreadid.y][12], g0[i.sv_groupthreadid.y][13], g0[i.sv_groupthreadid.y][14], g0[i.sv_groupthreadid.y][15]);
		r4 = float4(g1[3][(uint)(r0.x).x / 4 + 0], g1[3][(uint)(r0.x).x / 4 + 1], g1[3][(uint)(r0.x).x / 4 + 2], g1[3][(uint)(r0.x).x / 4 + 3]);
		r2 = r3 * r4 + r2;
		r3 = float4(g0[i.sv_groupthreadid.y][16], g0[i.sv_groupthreadid.y][17], g0[i.sv_groupthreadid.y][18], g0[i.sv_groupthreadid.y][19]);
		r4 = float4(g1[4][(uint)(r0.x).x / 4 + 0], g1[4][(uint)(r0.x).x / 4 + 1], g1[4][(uint)(r0.x).x / 4 + 2], g1[4][(uint)(r0.x).x / 4 + 3]);
		r2 = r3 * r4 + r2;
		r3 = float4(g0[i.sv_groupthreadid.y][20], g0[i.sv_groupthreadid.y][21], g0[i.sv_groupthreadid.y][22], g0[i.sv_groupthreadid.y][23]);
		r4 = float4(g1[5][(uint)(r0.x).x / 4 + 0], g1[5][(uint)(r0.x).x / 4 + 1], g1[5][(uint)(r0.x).x / 4 + 2], g1[5][(uint)(r0.x).x / 4 + 3]);
		r2 = r3 * r4 + r2;
		r3 = float4(g0[i.sv_groupthreadid.y][24], g0[i.sv_groupthreadid.y][25], g0[i.sv_groupthreadid.y][26], g0[i.sv_groupthreadid.y][27]);
		r4 = float4(g1[6][(uint)(r0.x).x / 4 + 0], g1[6][(uint)(r0.x).x / 4 + 1], g1[6][(uint)(r0.x).x / 4 + 2], g1[6][(uint)(r0.x).x / 4 + 3]);
		r2 = r3 * r4 + r2;
		r3 = float4(g0[i.sv_groupthreadid.y][28], g0[i.sv_groupthreadid.y][29], g0[i.sv_groupthreadid.y][30], g0[i.sv_groupthreadid.y][31]);
		r4 = float4(g1[7][(uint)(r0.x).x / 4 + 0], g1[7][(uint)(r0.x).x / 4 + 1], g1[7][(uint)(r0.x).x / 4 + 2], g1[7][(uint)(r0.x).x / 4 + 3]);
		r1 = r3 * r4 + r2;
		GroupMemoryBarrierWithGroupSync();
		r0.y = r0.y + 8;
	}
	r0.x = i.sv_dispatchthreadid.y * n + i.sv_dispatchthreadid.x;
	c[r0.x] = r1;
}
