RWStructuredBuffer<int> o : register(u0);

[numthreads(8, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	uint2 t0;
	o.GetDimensions(t0.x, t0.y);
	int t1 = sv_dispatchthreadid.x - 4;
	o[sv_dispatchthreadid.x] = t1 % (int)t0.x + ((t1 ^ 4) & -2147483648 ? -((uint)abs(t1) >> 2) : (uint)abs(t1) >> 2);
}
