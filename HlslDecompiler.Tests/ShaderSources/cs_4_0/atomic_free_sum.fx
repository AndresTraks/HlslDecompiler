uint count;

StructuredBuffer<uint> input : register(t0);
RWStructuredBuffer<float> output : register(u0);

groupshared uint g0[64];

struct CS_IN
{
	uint sv_groupindex : SV_GroupIndex;
	uint3 sv_dispatchthreadid : SV_DispatchThreadID;
};

[numthreads(64, 1, 1)]
void main(CS_IN i)
{
	uint t0 = input[i.sv_dispatchthreadid.x];
	g0[i.sv_groupindex] = t0 ^ (t0 >> 16);
	GroupMemoryBarrierWithGroupSync();
	uint t1 = 0;
	for (uint t2 = 0; t2 < 8; t2 = t2 + 1) {
		uint t3 = g0[t2 + i.sv_groupindex & 63];
		t1 = t1 + (t3 & 255);
	}
	output[i.sv_dispatchthreadid.x] = (float)t1 / (float)count;
}
