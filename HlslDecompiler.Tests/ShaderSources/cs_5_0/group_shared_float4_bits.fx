StructuredBuffer<float4> input : register(t0);
RWStructuredBuffer<float4> output : register(u0);

groupshared int4 g0;

struct CS_IN
{
	uint sv_groupindex : SV_GroupIndex;
	uint3 sv_dispatchthreadid : SV_DispatchThreadID;
};

[numthreads(32, 1, 1)]
void main(CS_IN i)
{
	if (i.sv_groupindex == 0) {
		g0.x = asuint(input[0].x);
		g0.y = asuint(input[0].y);
		g0.z = asuint(input[1].x);
		g0.w = 1065353217;
	}
	GroupMemoryBarrierWithGroupSync();
	int t0 = g0.w;
	int t1 = g0.x;
	int t2 = g0.y;
	int t3 = g0.z;
	output[i.sv_dispatchthreadid.x] = 2 * asfloat(int4(t1, t2, t3, t0));
}
