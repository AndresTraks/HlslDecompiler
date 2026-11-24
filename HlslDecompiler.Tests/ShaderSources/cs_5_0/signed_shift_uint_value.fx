cbuffer C : register(b0)
{
	uint n;
	int k;
};

StructuredBuffer<uint> s : register(t0);
RWStructuredBuffer<int> o : register(u0);

[numthreads(8, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	uint t0 = s[sv_dispatchthreadid.x];
	o[sv_dispatchthreadid.x] = ((int)(sv_dispatchthreadid.x - 4) >> 1) + ((int)t0 >> 2) + (t0 >> 3) + ((int)n >> (sv_dispatchthreadid.x & 3));
}
