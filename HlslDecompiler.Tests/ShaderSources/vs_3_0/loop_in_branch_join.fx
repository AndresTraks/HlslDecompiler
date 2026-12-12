bool b : register(b0);
int n : register(i0);
float4 k[4];
float4 m;

float4 main(float4 position : POSITION) : POSITION
{
	float4 t0;
	if (b) {
		t0 = position;
		[loop]
		for (int i = 0; i < n; i++) {
			t0 = t0 + k[i];
		}
	} else {
		t0 = position;
	}
	return sin(t0) * m + t0;
}
