int4 k;

StructuredBuffer<int> values : register(t0);
RWStructuredBuffer<int> output : register(u0);

[numthreads(64, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	uint t0 = values[sv_dispatchthreadid.x];
	output[sv_dispatchthreadid.x] = firstbithigh((int)t0) + firstbithigh(t0 + k.x);
}
