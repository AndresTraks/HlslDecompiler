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
	int t0 = sv_dispatchthreadid.x - 4;
	o[sv_dispatchthreadid.x] = t0 % (int)n + t0 / (int)s[sv_dispatchthreadid.x] + sv_dispatchthreadid.x % abs(k) + (int)(s[0] - 7) / (int)n;
}
