int n : register(i0);
float4 c;

float4 main() : COLOR
{
	float t0 = c.x;
	float t1 = c.y;
	float t2 = c.w;
	for (int i = 0; i < n; i++) {
		t1 = 2 * t1 + 1;
		t0 = t1 + c.z;
		t2 = t0 - c.w;
	}
	return float4(t0, t1, c.z, t2);
}
