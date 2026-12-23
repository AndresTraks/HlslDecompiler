cbuffer C : register(b0)
{
	int divisor;
};

Buffer<int> inp;
RWBuffer<int> outp : register(u0);

[numthreads(64, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	int t0 = inp.Load(sv_dispatchthreadid.x).x;
	int t1 = t0 % 16 + t0 / divisor;
	int t2 = (uint)(abs(t0)) / 7;
	int t3 = -t2;
	outp[sv_dispatchthreadid.x] = t1 + ((t0 ^ 7) & -2147483648 ? t3 : t2);
}
