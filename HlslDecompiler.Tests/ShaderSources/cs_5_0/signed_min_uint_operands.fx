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
	int t0 = sv_dispatchthreadid.x - 6;
	int t1 = sv_dispatchthreadid.x - 4;
	int t2 = s[0];
	int t3 = s[sv_dispatchthreadid.x];
	o[sv_dispatchthreadid.x] = max(t3, k) + min(t1, (int)n) + min(t2, t0);
}
