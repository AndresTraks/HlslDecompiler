Texture2D<float2> t;
RWTexture2D<float4> o : register(u0);

groupshared float2 g0[8][8];

struct CS_IN
{
	uint3 sv_groupthreadid : SV_GroupThreadID;
	uint3 sv_dispatchthreadid : SV_DispatchThreadID;
};

[numthreads(8, 8, 1)]
void main(CS_IN i)
{
	g0[i.sv_groupthreadid.y][i.sv_groupthreadid.x] = t.Load(int3(i.sv_dispatchthreadid.xy, 0)).xy;
	GroupMemoryBarrierWithGroupSync();
	int2 t0 = i.sv_groupthreadid.xy + 1;
	float2 t1 = g0[i.sv_groupthreadid.y][t0.x & 7];
	float2 t2 = g0[t0.y & 7][i.sv_groupthreadid.x];
	float2 t3 = t1 + t2;
	o[i.sv_dispatchthreadid.xy] = float4(t3, asfloat(asint(t3.x) ^ i.sv_groupthreadid.x), 1);
}
