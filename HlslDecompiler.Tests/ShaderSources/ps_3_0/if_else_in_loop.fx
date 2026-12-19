float count;
float threshold;

float4 main(float4 texcoord : TEXCOORD) : COLOR
{
	float t0 = 0;
	float4 t1 = 0;
	for (int i = 0; i < 255; i++) {
		if (t0 >= count) {
			break;
		}
		if (threshold < texcoord.x) {
			t1 = t1 + texcoord;
		} else {
			t1 = 0.5 * t1;
		}
		t0 = t0 + 1;
	}
	return t1;
}
