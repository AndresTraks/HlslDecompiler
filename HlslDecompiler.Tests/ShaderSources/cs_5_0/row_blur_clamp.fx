Texture2D src;
RWTexture2D<float4> dst : register(u0);

groupshared float4 g0[72];

struct CS_IN
{
	uint3 sv_groupthreadid : SV_GroupThreadID;
	uint3 sv_dispatchthreadid : SV_DispatchThreadID;
};

static const float weights[9] =
{
	0.016, 0.054, 0.121, 0.194, 0.227, 0.194, 0.121, 0.054, 0.016
};

[numthreads(64, 1, 1)]
void main(CS_IN i)
{
	uint4 t0 = i.sv_groupthreadid.x + uint4(4, 3, 5, 2);
	g0[t0.x] = src.Load(int3(i.sv_dispatchthreadid.xy, 0));
	if (i.sv_groupthreadid.x < 4) {
		int t1 = i.sv_dispatchthreadid.x - 4;
		uint t2 = i.sv_dispatchthreadid.x + 64;
		g0[i.sv_groupthreadid.x] = src.Load(int3(max(t1, 0), i.sv_dispatchthreadid.y, 0));
		g0[i.sv_groupthreadid.x + 68] = src.Load(int3(t2, i.sv_dispatchthreadid.y, 0));
	}
	GroupMemoryBarrierWithGroupSync();
	float4 t3 = 0;
	[unroll]
	for (int j = 0; j < 9; j++) {
		t3 += weights[j] * g0[i.sv_groupthreadid.x + j];
	}
	dst[i.sv_dispatchthreadid.xy] = t3;
}
