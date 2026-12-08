using UnityEngine;

public enum DocValidity { Valid, Invalid, Random }




// what a collected document asks the desk to deal
public class DocumentRequest
{
    public readonly DocValidity validity;
    public DocumentRequest(DocValidity validity) { this.validity = validity; }
}
