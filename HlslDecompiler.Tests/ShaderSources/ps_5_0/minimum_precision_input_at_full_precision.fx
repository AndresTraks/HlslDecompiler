struct PS_IN
{
	min10float4 a : A;
	min16float2 b : B;
};

float4 main(PS_IN i) : SV_Target
{
	precise float4 t0 = 3 * ((float4)i.a + 2) + 2 + dot((float2)i.b, float2(0.5, 0.25)) + (i.a < 0 ? 1.0 : 0);
	return t0;
}
