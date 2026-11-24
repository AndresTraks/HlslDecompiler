cbuffer C : register(b0)
{
	uint n;
	int k;
};

StructuredBuffer<uint> s : register(t0);
RWStructuredBuffer<uint> o : register(u0);

[numthreads(8, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	uint t0 = k - sv_dispatchthreadid.x;
	o[sv_dispatchthreadid.x] = (t0 >> 3) + max(s[sv_dispatchthreadid.x], t0) + (t0 < n ? 1 : 0) + t0 / 5 + firstbithigh(t0) + firstbithigh((int)t0);
}
