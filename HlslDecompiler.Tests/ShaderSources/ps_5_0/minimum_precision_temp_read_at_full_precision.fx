struct PS_IN
{
	min16float4 a : A;
	float4 b : B;
};

float4 main(PS_IN i) : SV_Target
{
	precise float4 t0 = (float4)(i.a * i.a + i.a) + i.b;
	return t0;
}
