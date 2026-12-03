= Implementering

#lorem(60)

== Implementeringsprincipper (LoD, Curley's Law, DRY, KISS)

#lorem(40)

// Fed linje som "mini-overskrift" uden nummer:
*Law of Demeter (LoD) - "Don't talk to strangers"*

#lorem(60)

*DRY - "Don't Repeat Yourself"*

#lorem(50)

// NB: < og > skal skrives som \< og \> i overskrifter og tekst,
// ellers tror Typst, at det er et label.
== Implementering af GenericPackage\<T\>

#lorem(45)

// ------------------------------------------------------------
//  EKSEMPEL: kodeblok med syntaksfremhævning.
//  Skriv sproget efter de tre backticks (java, sql, python ...).
//  Pak den ind i #figure(...) hvis den skal have nummer og tekst.
// ------------------------------------------------------------
#figure(
  ```java
  public class GenericPackage<T> {
      private String type;
      private String errorMessage;
      private T data;

      public GenericPackage(String type, T data) {
          this.type = type;
          this.data = data;
      }
  }
  ```,
  caption: [Den generiske pakke, der sendes mellem klient og server.],
) <kode:package>

Som vist i @kode:package #lorem(35)

== Implementering af netværksklasser (Klient/Server)

#lorem(65)

== Implementering af DDL

#lorem(55)

== Implementering af List-klasser

#lorem(50)

== Implementering af DAO-klasser

#lorem(55)
