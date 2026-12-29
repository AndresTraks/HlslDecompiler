int n;

RWStructuredBuffer<float4> buf : register(u0);

[numthreads(8, 1, 1)]
void main()
{
	for (int i = 0; i < n; i++) {
		buf[i] = 2 * buf[(i + 3) & 7];
	}
}
