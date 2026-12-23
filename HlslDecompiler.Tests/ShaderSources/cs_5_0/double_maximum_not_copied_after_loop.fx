cbuffer C : register(b0)
{
	uint count : packoffset(c0);
	double threshold : packoffset(c0.z);
};

StructuredBuffer<float> vals : register(t0);
RWStructuredBuffer<double> acc : register(u0);

[numthreads(1, 1, 1)]
void main()
{
	double t0 = 0;
	double t1 = 0;
	double t2 = -1.#INF;
	for (uint t3 = 0; t3 < count; t3++) {
		double t4 = (double)(vals[t3]);
		double t5 = t4 - t1 + t0;
		t1 = t5 - t0 - (t4 - t1);
		t0 = t5;
		t2 = max(t2, t4);
	}
	acc[0] = t0;
	acc[1] = t2;
	acc[2] = (double)(threshold < t0 ? 1.0 : 0);
	acc[3] = (double)(int)(t0 * 0.5);
	acc[4] = (double)(uint)abs(t2);
}
