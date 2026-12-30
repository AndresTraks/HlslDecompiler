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
	o[sv_dispatchthreadid.x] = max((int)s[sv_dispatchthreadid.x], k) + min((int)sv_dispatchthreadid.x - 4, (int)n) + min((int)s[0], (int)sv_dispatchthreadid.x - 6);
}
