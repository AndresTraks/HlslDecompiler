min16float4 c;
int n;

float4 main(min16float4 color : COLOR) : SV_Target
{
	min16float4 t0 = color;
	for (int i = 0; i < n; i++) {
		t0 = t0 * c + color;
	}
	return t0;
}
