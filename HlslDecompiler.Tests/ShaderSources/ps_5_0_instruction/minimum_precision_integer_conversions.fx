min16float scale;
uint bits;
int offset;

float4 main(float4 color : COLOR) : SV_Target
{
	float4 o;

	int r0;
	min16float2 r1;
	r0 = countbits(bits);
	r1.x = (float)(uint)r0.x;
	r1.x = r1.x + scale;
	r1.x = rsqrt(r1.x);
	r1.y = (float)offset;
	o = color * (float4)(r1.x) + (float4)(r1.y);

	return o;
}
