cbuffer cb : register(b0)
{
	uint n;
};

StructuredBuffer<float4> a : register(t0);
StructuredBuffer<float4> b : register(t1);
RWStructuredBuffer<float4> c : register(u0);

groupshared float4 g0[8][8];
groupshared float4 g1[8][8];

struct CS_IN
{
	uint3 sv_groupthreadid : SV_GroupThreadID;
	uint3 sv_dispatchthreadid : SV_DispatchThreadID;
};

[numthreads(8, 8, 1)]
void main(CS_IN i)
{
	float4 t0 = 0;
	for (uint t1 = 0; t1 < n; t1 += 8) {
		g0[i.sv_groupthreadid.y][i.sv_groupthreadid.x] = a[i.sv_dispatchthreadid.y * n + t1 + i.sv_groupthreadid.x];
		g1[i.sv_groupthreadid.y][i.sv_groupthreadid.x] = b[(t1 + i.sv_groupthreadid.y) * n + i.sv_dispatchthreadid.x];
		GroupMemoryBarrierWithGroupSync();
		float4 t2 = t0;
		[unroll]
		for (int j = 0; j < 8; j++) {
			t2 += g0[i.sv_groupthreadid.y][j] * g1[j][i.sv_groupthreadid.x];
		}
		t0 = t2;
		GroupMemoryBarrierWithGroupSync();
	}
	c[i.sv_dispatchthreadid.y * n + i.sv_dispatchthreadid.x] = t0;
}
